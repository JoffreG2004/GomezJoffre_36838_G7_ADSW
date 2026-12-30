using System.Security.Cryptography;
using System.Text.RegularExpressions;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Archivos;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Estado del QR de un Colaborador (RF-03.05). La imagen solo viene cuando el QR está Activo; el token nunca sale como texto.</summary>
public record EstadoQR(PersonalObra Persona, string Estado, CodigoQR? Codigo, List<CodigoQR> Historial, byte[]? Imagen);

/// <summary>Archivo listo para descargar.</summary>
public record ArchivoGenerado(string Nombre, string TipoMime, byte[] Contenido);

/// <summary>CU-03 Gestionar Códigos QR del Personal. Un Colaborador tiene como máximo un QR Activo.</summary>
public class ControlQR
{
    public const string PendienteGeneracion = "Pendiente de generación";
    public static readonly string[] Formatos = { "PDF", "PNG" }, Estados = { "Activo", PendienteGeneracion, "Inactivo" };

    private readonly Almacen datos;
    private readonly ControlBitacora bitacora;

    public ControlQR(Almacen datos, ControlBitacora bitacora)
    {
        this.datos = datos;
        this.bitacora = bitacora;
    }

    private CodigoQR? Activo(string idPersonal) => datos.CodigosQR.Filtrar(c => c.IdPersonal == idPersonal && c.Estado == "Activo").FirstOrDefault();

    // ---------------- RF-03.01 Generar o reemplazar ----------------
    public Resultado<CodigoQR> Generar(Actor actor, string idPersonal)
    {
        const string accion = Permisos.GestionarQR;
        if (bitacora.SinPermiso<CodigoQR>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var p = datos.Personal.Buscar(idPersonal);
            if (p is not { TipoPersonal: Catalogos.Colaborador, Estado: "Activo" } || !Regex.IsMatch(p.Id, "^PER-[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$"))
                return bitacora.Rechazar<CodigoQR>(actor, accion, p?.NombreCompleto ?? "", "El código QR solo se genera para un Colaborador Activo.");

            string token;
            do token = "RBG-SCA-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();     // 128 bits al azar
            while (datos.CodigosQR.Filtrar(c => c.Token == token).Count > 0);

            // El anterior se inactiva y el nuevo se activa en una sola operación
            var anterior = Activo(idPersonal);
            if (anterior != null)
            {
                anterior.Estado = "Inactivo"; anterior.FechaDesactivacion = Reloj.Ahora; anterior.IdResponsableDesactivacion = actor.IdCuenta; anterior.MotivoDesactivacion = "Reemplazado por un código nuevo";
            }
            var nuevo = new CodigoQR { Id = Servicio<CodigoQR>.NuevoId(), IdPersonal = idPersonal, Token = token, FechaGeneracion = Reloj.Ahora, IdResponsable = actor.IdCuenta };
            datos.CodigosQR.GuardarJuntos(anterior == null ? new() : new() { anterior }, new() { nuevo });
            bitacora.Registrar(actor, accion, p.NombreCompleto, anterior == null ? "Generación de código QR." : "Reemplazo de código QR.",
                new[] { new Cambio("Código QR", anterior == null ? PendienteGeneracion : "Activo " + anterior.Id, "Activo " + nuevo.Id) });
            return Resultado<CodigoQR>.Ok(anterior == null ? $"Código QR generado para {p.NombreCompleto}." : $"Código QR de {p.NombreCompleto} reemplazado. El anterior ya no sirve para marcar.", nuevo);
        }
    }

    // ---------------- RF-03.03 Desactivar ----------------
    public Resultado<CodigoQR> Desactivar(Actor actor, string idPersonal, string? motivo)
    {
        const string accion = Permisos.GestionarQR;
        if (bitacora.SinPermiso<CodigoQR>(actor, accion) is { } error) return error;
        lock (datos.Candado)
        {
            var qr = Activo(idPersonal);
            if (qr == null) return Resultado<CodigoQR>.Error("El código QR no existe o ya está Inactivo. No se hizo ningún cambio.");
            if (Validar.Motivo(motivo) is { } falta) return Resultado<CodigoQR>.Error(falta);
            qr.Estado = "Inactivo"; qr.FechaDesactivacion = Reloj.Ahora; qr.MotivoDesactivacion = Validar.Limpiar(motivo); qr.IdResponsableDesactivacion = actor.IdCuenta;
            datos.CodigosQR.Actualizar(qr);
            bitacora.Registrar(actor, accion, datos.NombreDe(idPersonal), "Desactivación de código QR. Motivo: " + qr.MotivoDesactivacion, new[] { new Cambio("Código QR", "Activo", "Inactivo") });
            return Resultado<CodigoQR>.Ok($"Código QR de {datos.NombreDe(idPersonal)} desactivado. Su enlace personal no cambia.", qr);
        }
    }

    // ---------------- RF-03.02 Exportar y RF-03.04 Descargar el propio ----------------
    public Resultado<ArchivoGenerado> Exportar(Actor actor, string idPersonal, string? formato) =>
        bitacora.SinPermiso<ArchivoGenerado>(actor, Permisos.ExportarQR) ?? Archivo(actor, Permisos.ExportarQR, idPersonal, formato);

    /// <summary>El Colaborador descarga su QR. La identidad sale de su cuenta: no hay forma de pedir el de otra persona.</summary>
    public Resultado<ArchivoGenerado> ExportarPropio(Actor actor, string? formato) =>
        bitacora.SinPermiso<ArchivoGenerado>(actor, Permisos.VerQRPropio) ?? Archivo(actor, Permisos.VerQRPropio, actor.IdPersonal, formato);

    private Resultado<ArchivoGenerado> Archivo(Actor actor, string accion, string idPersonal, string? formato)
    {
        if (!Formatos.Contains(formato)) return Resultado<ArchivoGenerado>.Error("Formato: elige PDF o PNG.");
        var p = datos.Personal.Buscar(idPersonal);
        var qr = Activo(idPersonal);
        if (p == null || qr == null) return Resultado<ArchivoGenerado>.Error("El código QR no está disponible: no existe o está Inactivo.");
        var contenido = ImagenQR.Credencial(qr.Token, p.Nombres, p.Apellidos, qr.FechaGeneracion, formato!);
        bitacora.Registrar(actor, accion, p.NombreCompleto, $"Exportación de código QR en {formato}.");
        return Resultado<ArchivoGenerado>.Ok("Código QR exportado.", new ArchivoGenerado($"QR_{p.NombreCompleto.Replace(' ', '_')}.{formato!.ToLower()}", formato == "PDF" ? "application/pdf" : "image/png", contenido));
    }

    // ---------------- RF-03.05 Consultar estado ----------------
    /// <summary>Colaboradores que cumplen la búsqueda, sin la imagen del QR: esa solo se dibuja para la persona elegida.</summary>
    public Resultado<List<EstadoQR>> Consultar(Actor actor, string? nombre, string? estado)
    {
        if (bitacora.SinPermiso<List<EstadoQR>>(actor, Permisos.ConsultarQR) is { } error) return error;
        if (Validar.FiltroNombre(nombre) is { } falta) return Resultado<List<EstadoQR>>.Error(falta);
        if (!string.IsNullOrEmpty(estado) && Validar.Catalogo("Estado", estado, Estados) is { } otro) return Resultado<List<EstadoQR>>.Error(otro);
        var lista = Todos().Where(q => Validar.Contiene(q.Persona.NombreCompleto, nombre) && (string.IsNullOrEmpty(estado) || q.Estado == estado)).OrderBy(q => q.Persona.NombreCompleto).ToList();
        bitacora.Registrar(actor, Permisos.ConsultarQR, "Códigos QR", $"Consulta de estado: {lista.Count} {(lista.Count == 1 ? "colaborador" : "colaboradores")}.");
        return Resultado<List<EstadoQR>>.Ok("", lista);
    }

    /// <summary>El QR de un Colaborador, con su imagen y su historial.</summary>
    public Resultado<EstadoQR> ConsultarUno(Actor actor, string? idPersonal)
    {
        if (bitacora.SinPermiso<EstadoQR>(actor, Permisos.ConsultarQR) is { } error) return error;
        return datos.Personal.Buscar(idPersonal ?? "") is { TipoPersonal: Catalogos.Colaborador } p ? Resultado<EstadoQR>.Ok("", EstadoDe(p)) : Resultado<EstadoQR>.Error("Colaborador: no existe.");
    }

    /// <summary>Cuántos Colaboradores hay en cada estado del QR.</summary>
    public Dictionary<string, int> Contar(Actor actor)
    {
        var todos = actor.Puede(Permisos.ConsultarQR) ? Todos() : new();
        return Estados.ToDictionary(e => e, e => todos.Count(q => q.Estado == e));
    }

    private List<EstadoQR> Todos()
    {
        var codigos = datos.CodigosQR.Listar().ToLookup(c => c.IdPersonal);
        return datos.Personal.Filtrar(p => p.TipoPersonal == Catalogos.Colaborador).Select(p => Armar(p, codigos[p.Id])).ToList();
    }

    public Resultado<EstadoQR> ConsultarPropio(Actor actor)
    {
        if (bitacora.SinPermiso<EstadoQR>(actor, Permisos.VerQRPropio) is { } error) return error;
        var p = datos.Personal.Buscar(actor.IdPersonal);
        if (p is not { TipoPersonal: Catalogos.Colaborador }) return bitacora.Rechazar<EstadoQR>(actor, Permisos.VerQRPropio, actor.Correo, "Tu cuenta no está vinculada con un Colaborador.");
        return Resultado<EstadoQR>.Ok("", EstadoDe(p));
    }

    private EstadoQR EstadoDe(PersonalObra p)
    {
        var q = Armar(p, datos.CodigosQR.Filtrar(c => c.IdPersonal == p.Id));
        return q.Estado == "Activo" ? q with { Imagen = ImagenQR.Png(q.Codigo!.Token) } : q;
    }

    private static EstadoQR Armar(PersonalObra p, IEnumerable<CodigoQR> codigos)
    {
        var historial = codigos.OrderByDescending(c => c.FechaGeneracion).ToList();
        var vigente = historial.FirstOrDefault(c => c.Estado == "Activo") ?? historial.FirstOrDefault();
        return new EstadoQR(p, vigente?.Estado ?? PendienteGeneracion, vigente, historial, null);
    }
}

using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Datos personales y documentales del formulario. Los usan el personal de obra y los titulares administrativos.</summary>
public class DatosPersona
{
    public string? Nombres { get; set; }
    public string? Apellidos { get; set; }
    public string? TipoPersonal { get; set; }           // solo personal de obra
    public string? TipoDocumento { get; set; }
    public string? Documento { get; set; }
    public string? PaisDocumento { get; set; }
    public string? Telefono { get; set; }
    public string? Cargo { get; set; }
    public string? Motivo { get; set; }                 // obligatorio al cambiar el tipo o el documento

    /// <summary>Quita espacios, pasa el documento a mayúsculas y fija EC para la cédula ecuatoriana.</summary>
    public DatosPersona Normalizar()
    {
        Nombres = Validar.Limpiar(Nombres); Apellidos = Validar.Limpiar(Apellidos); Telefono = Validar.Limpiar(Telefono); Cargo = Validar.Limpiar(Cargo);
        Documento = Validar.Limpiar(Documento).ToUpperInvariant(); PaisDocumento = TipoDocumento == Catalogos.Cedula ? "EC" : Validar.Limpiar(PaisDocumento).ToUpperInvariant(); Motivo = Validar.Limpiar(Motivo);
        return this;
    }

    public List<string> Revisar() => Validar.Errores(Validar.Nombre("Nombres", Nombres), Validar.Nombre("Apellidos", Apellidos), Validar.Documento(TipoDocumento, Documento, PaisDocumento), Validar.Telefono(Telefono), Validar.Cargo(Cargo));
}

/// <summary>Persona con lo que muestra la consulta (RF-04.05). El documento ya viene oculto si el rol no puede verlo.</summary>
public record DetallePersona(PersonalObra Persona, string Documento, string ObraActual, string EstadoCuenta);

/// <summary>CU-04 Gestionar Personal de Obra. Cada persona se registra una sola vez y nunca se elimina.</summary>
public class ControlPersonal
{
    private const string Accion = Permisos.GestionarPersonal;
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;

    public ControlPersonal(Almacen datos, ReglasObra reglas, ControlBitacora bitacora)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
    }

    // ---------------- RF-04.01 Registrar ----------------
    public Resultado<PersonalObra> Registrar(Actor actor, DatosPersona d)
    {
        if (bitacora.SinPermiso<PersonalObra>(actor, Accion) is { } error) return error;
        d.Normalizar();
        lock (datos.Candado)
        {
            var errores = d.Revisar();
            if (Validar.Catalogo("Tipo de personal", d.TipoPersonal, Catalogos.TiposPersonal) is { } e) errores.Add(e);
            if (errores.Count > 0) return Resultado<PersonalObra>.Error(errores);
            if (datos.DocumentoOcupado(d.TipoDocumento!, d.Documento!, d.PaisDocumento!, "") is { } titular)
                return Resultado<PersonalObra>.Error($"Número de documento: ya pertenece a {titular}. No se creó otro registro.");

            var p = new PersonalObra { Id = "PER-" + Servicio<PersonalObra>.NuevoId() };
            Copiar(d, p);
            p.TipoPersonal = d.TipoPersonal!;
            datos.Personal.Agregar(p);
            bitacora.Registrar(actor, Accion, p.NombreCompleto, "Registro de personal de obra.", Comparar(new PersonalObra { TipoPersonal = "", PaisDocumento = "" }, p));
            return Resultado<PersonalObra>.Ok($"{p.NombreCompleto} registrado como {p.TipoPersonal}. No se creó una cuenta: regístrala en Usuarios" + (p.TipoPersonal == Catalogos.Colaborador ? ", porque todo Colaborador debe tener una." : "."), p);
        }
    }

    // ---------------- RF-04.02 Actualizar ----------------
    public Resultado<PersonalObra> Actualizar(Actor actor, string idPersonal, DatosPersona d, bool confirmado)
    {
        if (bitacora.SinPermiso<PersonalObra>(actor, Accion) is { } error) return error;
        d.Normalizar();
        lock (datos.Candado)
        {
            var actual = datos.Personal.Buscar(idPersonal);
            if (actual == null) return Resultado<PersonalObra>.Error("La persona no existe.");
            var errores = d.Revisar();
            if (Validar.Catalogo("Tipo de personal", d.TipoPersonal, Catalogos.TiposPersonal) is { } e) errores.Add(e);
            if (errores.Count > 0) return Resultado<PersonalObra>.Error(errores);

            var nueva = datos.Personal.Buscar(idPersonal)!;
            Copiar(d, nueva);
            nueva.TipoPersonal = d.TipoPersonal!;
            var cambios = Comparar(actual, nueva);
            if (cambios.Count == 0) return Resultado<PersonalObra>.Error("No hay cambios: modifica al menos un dato.");

            bool cambiaTipo = actual.TipoPersonal != nueva.TipoPersonal;
            bool cambiaDocumento = (actual.TipoDocumento, actual.Documento, actual.PaisDocumento) != (nueva.TipoDocumento, nueva.Documento, nueva.PaisDocumento);
            if ((cambiaTipo || cambiaDocumento) && Validar.Motivo(d.Motivo) is { } faltaMotivo) return Resultado<PersonalObra>.Error(faltaMotivo + " Es obligatorio al cambiar el tipo o el documento.");
            if (cambiaDocumento && datos.DocumentoOcupado(nueva.TipoDocumento, nueva.Documento, nueva.PaisDocumento, idPersonal) is { } titular) return Resultado<PersonalObra>.Error($"Número de documento: ya pertenece a {titular}.");
            if (cambiaTipo && DependenciasTipo(actual, nueva.TipoPersonal) is { Count: > 0 } dependencias)
                return bitacora.Rechazar<PersonalObra>(actor, Accion, actual.NombreCompleto, $"No se puede cambiar el tipo a {nueva.TipoPersonal}. Primero resuelve: {string.Join("; ", dependencias)}.");
            if (!confirmado) return Resultado<PersonalObra>.Confirmar($"Revisa los cambios de {actual.NombreCompleto} antes de guardarlos.", cambios);

            datos.Personal.Actualizar(nueva);
            bitacora.Registrar(actor, Accion, nueva.NombreCompleto, "Actualización de personal de obra." + (d.Motivo == "" ? "" : " Motivo: " + d.Motivo), cambios);
            return Resultado<PersonalObra>.Ok($"Datos de {nueva.NombreCompleto} actualizados.", nueva);
        }
    }

    // Lo que impide cambiar de Colaborador a Supervisor o al revés
    private List<string> DependenciasTipo(PersonalObra p, string tipoNuevo)
    {
        var lista = datos.Asignaciones.Filtrar(a => a.IdPersonal == p.Id && reglas.Estado(a) != ReglasObra.Cerrada).Select(a => $"su asignación {reglas.Estado(a)} en {reglas.NombreObra(a.IdObra)}").ToList();
        lista.AddRange(reglas.Abiertas(j => j.IdPersonal == p.Id).Select(j => $"su jornada abierta del {ReglasObra.Fecha(j.Fecha)}"));
        if (datos.CodigosQR.Filtrar(q => q.IdPersonal == p.Id && q.Estado == "Activo").Count > 0) lista.Add("su código QR Activo");
        if (datos.CuentaDe(p.Id) is { } cuenta && datos.Roles.Buscar(cuenta.IdRol) is { } rol && Permisos.Incompatibles(rol.Permisos, tipoNuevo).Count > 0) lista.Add($"el rol {rol.Nombre} de su cuenta");
        return lista;
    }

    private static void Copiar(DatosPersona d, PersonalObra p)
    {
        p.Nombres = d.Nombres!; p.Apellidos = d.Apellidos!; p.TipoDocumento = d.TipoDocumento!; p.Documento = d.Documento!;
        p.PaisDocumento = d.PaisDocumento!; p.Telefono = d.Telefono!; p.Cargo = d.Cargo!;
    }

    private static List<Cambio> Comparar(PersonalObra a, PersonalObra b) => new Cambio[]
    {
        new("Nombres", a.Nombres, b.Nombres), new("Apellidos", a.Apellidos, b.Apellidos), new("Tipo de personal", a.TipoPersonal, b.TipoPersonal),
        new("Tipo de documento", a.TipoDocumento, b.TipoDocumento), new("Número de documento", a.Documento, b.Documento), new("País emisor", a.PaisDocumento, b.PaisDocumento),
        new("Teléfono", a.Telefono, b.Telefono), new("Cargo", a.Cargo, b.Cargo)
    }.Where(c => c.Anterior != c.Nuevo).ToList();

    // ---------------- RF-04.03 Inactivar ----------------
    public Resultado<PersonalObra> Inactivar(Actor actor, string idPersonal, string? motivo)
    {
        if (bitacora.SinPermiso<PersonalObra>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var p = datos.Personal.Buscar(idPersonal);
            if (p?.Estado != "Activo") return Resultado<PersonalObra>.Error("La persona no existe o ya está Inactiva.");
            if (Validar.Motivo(motivo) is { } falta) return Resultado<PersonalObra>.Error(falta);
            var bloqueos = reglas.Abiertas(j => j.IdPersonal == p.Id).Select(j => $"jornada abierta del {ReglasObra.Fecha(j.Fecha)} en {reglas.NombreObra(j.IdObra)}")
                .Concat(datos.Asignaciones.Filtrar(a => a.IdPersonal == p.Id && reglas.Estado(a) == ReglasObra.Vigente).Select(a => $"asignación vigente en {reglas.NombreObra(a.IdObra)}")).ToList();
            if (bloqueos.Count > 0) return bitacora.Rechazar<PersonalObra>(actor, Accion, p.NombreCompleto, $"No se puede inactivar a {p.NombreCompleto}. Primero cierra: {string.Join("; ", bloqueos)}.");

            string m = Validar.Limpiar(motivo);
            var cambios = new List<Cambio> { new("Estado", "Activo", "Inactivo") };
            p.Estado = "Inactivo";
            datos.Personal.Actualizar(p);
            foreach (var qr in datos.CodigosQR.Filtrar(q => q.IdPersonal == p.Id && q.Estado == "Activo"))
            {
                qr.Estado = "Inactivo"; qr.FechaDesactivacion = Reloj.Ahora; qr.IdResponsableDesactivacion = actor.IdCuenta; qr.MotivoDesactivacion = m;
                datos.CodigosQR.Actualizar(qr);
                cambios.Add(new("Código QR", "Activo", "Inactivo"));
            }
            if (datos.CuentaDe(p.Id) is { } cuenta && cuenta.Estado != Catalogos.CuentaInactiva)
            {
                cambios.Add(new("Cuenta", cuenta.Estado, Catalogos.CuentaInactiva));
                ControlUsuarios.CerrarAccesos(cuenta);
                cuenta.Estado = Catalogos.CuentaInactiva;
                datos.Usuarios.Actualizar(cuenta);
            }
            bitacora.Registrar(actor, Accion, p.NombreCompleto, "Inactivación de personal de obra. Motivo: " + m, cambios);
            return Resultado<PersonalObra>.Ok($"{p.NombreCompleto} quedó Inactivo, junto con su código QR y su cuenta. Su historial se conserva.", p);
        }
    }

    // ---------------- RF-04.04 Reactivar ----------------
    public Resultado<PersonalObra> Reactivar(Actor actor, string idPersonal, string? motivo)
    {
        if (bitacora.SinPermiso<PersonalObra>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var p = datos.Personal.Buscar(idPersonal);
            if (p?.Estado != "Inactivo") return Resultado<PersonalObra>.Error("La persona no existe o ya está Activa.");
            if (Validar.Motivo(motivo) is { } falta) return Resultado<PersonalObra>.Error(falta);
            if (datos.DocumentoOcupado(p.TipoDocumento, p.Documento, p.PaisDocumento, p.Id) is { } titular) return Resultado<PersonalObra>.Error($"No se puede reactivar: su documento también está registrado a nombre de {titular}. Resuelve primero esa duplicidad.");
            p.Estado = "Activo";
            datos.Personal.Actualizar(p);
            bitacora.Registrar(actor, Accion, p.NombreCompleto, "Reactivación de personal de obra. Motivo: " + Validar.Limpiar(motivo), new[] { new Cambio("Estado", "Inactivo", "Activo") });
            return Resultado<PersonalObra>.Ok($"{p.NombreCompleto} quedó Activo. Su cuenta, su código QR y sus asignaciones siguen como estaban: actívalos por separado.", p);
        }
    }

    // ---------------- RF-04.05 Consultar ----------------
    public Resultado<List<DetallePersona>> Consultar(Actor actor, string? nombre, string? documento, string? tipo, string? cargo, string? idObra, string? estado)
    {
        if (bitacora.SinPermiso<List<DetallePersona>>(actor, Permisos.VerPersonal) is { } error) return error;
        string doc = Validar.Limpiar(documento).ToUpperInvariant();
        var errores = Validar.Errores(
            Validar.Limpiar(nombre).Length <= 60 ? null : "Nombre: máximo 60 caracteres.",
            doc == "" || doc.Length is >= 5 and <= 20 ? null : "Documento: escribe entre 5 y 20 caracteres.",
            Validar.Limpiar(cargo).Length <= 80 ? null : "Cargo: máximo 80 caracteres.",
            string.IsNullOrEmpty(tipo) ? null : Validar.Catalogo("Tipo de personal", tipo, Catalogos.TiposPersonal),
            string.IsNullOrEmpty(estado) ? null : Validar.Catalogo("Estado", estado, new[] { "Activo", "Inactivo" }),
            string.IsNullOrEmpty(idObra) || datos.Obras.Buscar(idObra) != null ? null : "Obra: no existe.");
        if (errores.Count > 0) return Resultado<List<DetallePersona>>.Error(errores);

        var ahora = Reloj.Ahora;
        bool verDocumento = actor.Puede(Permisos.VerDocumento);
        var lista = datos.Personal.Listar().Where(p => Validar.Contiene(p.NombreCompleto, nombre) && p.Documento.Contains(doc) && Validar.Contiene(p.Cargo, cargo)
                && (string.IsNullOrEmpty(tipo) || p.TipoPersonal == tipo) && (string.IsNullOrEmpty(estado) || p.Estado == estado))
            .Select(p => (Persona: p, Obras: reglas.VigentesDe(p.Id, ahora)))
            .Where(x => string.IsNullOrEmpty(idObra) || x.Obras.Any(a => a.IdObra == idObra))
            .Select(x => new DetallePersona(x.Persona, verDocumento ? x.Persona.Documento : Ocultar(x.Persona.Documento),
                x.Obras.Count == 0 ? "Sin asignación" : string.Join(", ", x.Obras.Select(a => reglas.NombreObra(a.IdObra))), datos.CuentaDe(x.Persona.Id)?.Estado ?? "Sin cuenta"))
            .OrderBy(x => x.Persona.Estado).ThenBy(x => x.Persona.NombreCompleto).ToList();
        if (verDocumento) bitacora.Registrar(actor, Permisos.VerPersonal, "Personal de obra", $"Consulta con documentos visibles: {lista.Count} registros.");
        return Resultado<List<DetallePersona>>.Ok("", lista);
    }

    /// <summary>Deja visibles solo los últimos 3 caracteres.</summary>
    public static string Ocultar(string documento) => new string('•', Math.Max(0, documento.Length - 3)) + documento[^Math.Min(3, documento.Length)..];
}

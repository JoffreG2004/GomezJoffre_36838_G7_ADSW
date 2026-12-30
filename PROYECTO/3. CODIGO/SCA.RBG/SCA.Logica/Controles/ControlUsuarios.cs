using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Archivos;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Datos para crear una cuenta: el titular es personal ya registrado o un administrativo con sus propios datos.</summary>
public class DatosUsuario : DatosPersona
{
    public const string DePersonal = "Personal de obra";
    public string? TipoTitular { get; set; }
    public string? IdPersonal { get; set; }
    public string? Correo { get; set; }
}

/// <summary>Cuenta con lo que muestra la consulta (RF-08.10).</summary>
public record DetalleUsuario(CuentaUsuario Cuenta, string Titular, string TipoTitular, string Rol, List<string> Permisos);

/// <summary>CU-08 Gestionar Usuarios. Cada titular tiene una sola cuenta y cada cuenta un solo rol.</summary>
public class ControlUsuarios
{
    private const string Accion = Permisos.GestionarUsuarios;
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;
    private readonly ControlAcceso acceso;
    private readonly BuzonCorreo buzon;
    private readonly ArchivoEvidencias archivos;

    public ControlUsuarios(Almacen datos, ReglasObra reglas, ControlBitacora bitacora, ControlAcceso acceso, BuzonCorreo buzon, ArchivoEvidencias archivos)
    {
        this.datos = datos;
        this.reglas = reglas;
        this.bitacora = bitacora;
        this.acceso = acceso;
        this.buzon = buzon;
        this.archivos = archivos;
    }

    /// <summary>Cierra las sesiones abiertas e invalida los enlaces pendientes de la cuenta.</summary>
    public static void CerrarAccesos(CuentaUsuario cuenta)
    {
        cuenta.VersionSesion++;
        cuenta.Token = "";
        cuenta.TokenVence = null;
    }

    // ---------------- RF-08.01 Registrar ----------------
    public Resultado<CuentaUsuario> Registrar(Actor actor, DatosUsuario d, string urlBase)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        d.Normalizar();
        string correo = Validar.NormalizarCorreo(d.Correo);
        var cuenta = new CuentaUsuario { Id = Servicio<CuentaUsuario>.NuevoId(), Correo = correo, Estado = Catalogos.CuentaPendiente };
        lock (datos.Candado)
        {
            var errores = Validar.Errores(Validar.Catalogo("Tipo de titular", d.TipoTitular, new[] { DatosUsuario.DePersonal, Catalogos.Administrativo }), RevisarCorreo(correo, ""));
            if (d.TipoTitular == DatosUsuario.DePersonal)
            {
                var p = datos.Personal.Buscar(d.IdPersonal);
                if (p?.Estado != "Activo") errores.Add("Personal de obra: elige una persona registrada y Activa. Si no existe, regístrala primero en Personal.");
                else if (datos.CuentaDe(p.Id) is { } existente) errores.Add($"Personal de obra: {p.NombreCompleto} ya tiene la cuenta {existente.Correo} ({existente.Estado}).");
                cuenta.IdPersonal = p?.Id ?? "";
            }
            else if (d.TipoTitular == Catalogos.Administrativo)
            {
                errores.AddRange(d.Revisar());
                if (errores.Count == 0 && datos.DocumentoOcupado(d.TipoDocumento!, d.Documento!, d.PaisDocumento!, "") is { } titular) errores.Add($"Número de documento: ya pertenece a {titular}.");
                Copiar(d, cuenta);
            }
            if (errores.Count > 0) return Resultado<CuentaUsuario>.Error(errores);
            datos.Usuarios.Agregar(cuenta);
            bitacora.Registrar(actor, Accion, datos.TitularDe(cuenta), "Registro de cuenta sin rol.", new[] { new Cambio("Correo", "Sin registro", correo), new Cambio("Estado", "Sin registro", cuenta.Estado) });
        }
        bool enviado = acceso.EnviarActivacion(cuenta, urlBase);
        return Resultado<CuentaUsuario>.Ok($"Cuenta de {datos.TitularDe(cuenta)} creada: Pendiente de activación y sin rol. Asígnale un rol para que pueda activarla. "
            + (enviado ? (buzon.EnvioReal ? $"El enlace se envió a {correo}." : "El correo no está configurado: el enlace quedó en la carpeta CorreosEnviados.") : "No se pudo enviar el enlace: usa Reenviar enlace."), cuenta);
    }

    public Resultado<CuentaUsuario> ReenviarActivacion(Actor actor, string idCuenta, string urlBase)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        var cuenta = datos.Usuarios.Buscar(idCuenta);
        if (cuenta?.Estado != Catalogos.CuentaPendiente) return Resultado<CuentaUsuario>.Error("Solo se reenvía el enlace a una cuenta Pendiente de activación.");
        bool enviado = acceso.EnviarActivacion(cuenta, urlBase);
        bitacora.Registrar(actor, Accion, datos.TitularDe(cuenta), "Reenvío del enlace de activación.", null, enviado ? ControlBitacora.Correcto : ControlBitacora.Rechazado);
        return enviado ? Resultado<CuentaUsuario>.Ok($"Enlace nuevo para {cuenta.Correo}. El anterior dejó de servir." + (buzon.EnvioReal ? "" : " Quedó en la carpeta CorreosEnviados."), cuenta)
            : Resultado<CuentaUsuario>.Error("No se pudo enviar el correo. La cuenta sigue Pendiente: inténtalo de nuevo.");
    }

    private string? RevisarCorreo(string correo, string idPropio) =>
        Validar.Correo(correo) ?? (!buzon.DominioAutorizado(correo) ? $"Correo: usa un dominio autorizado por RBG ({buzon.Dominios})."
            : datos.Usuarios.Filtrar(u => u.Id != idPropio && u.Correo == correo).FirstOrDefault() is { } otra ? $"Correo: ya lo usa la cuenta de {datos.TitularDe(otra)}." : null);

    private static void Copiar(DatosPersona d, CuentaUsuario c)
    {
        c.Nombres = d.Nombres!; c.Apellidos = d.Apellidos!; c.TipoDocumento = d.TipoDocumento ?? ""; c.Documento = d.Documento!;
        c.PaisDocumento = d.PaisDocumento!; c.Telefono = d.Telefono!; c.Cargo = d.Cargo!;
    }

    // ---------------- RF-08.02 Asignar usuarios a un rol ----------------
    public Resultado<List<CuentaUsuario>> AsignarRol(Actor actor, string idRol, List<string> idsCuenta, bool confirmado)
    {
        if (bitacora.SinPermiso<List<CuentaUsuario>>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var rol = datos.Roles.Buscar(idRol);
            if (rol?.Estado != "Activo") return Resultado<List<CuentaUsuario>>.Error("Rol: elige un rol Activo.");
            if (Permisos.Lista(rol.Permisos).Length == 0) return Resultado<List<CuentaUsuario>>.Error($"El rol {rol.Nombre} no tiene permisos. Defínelos antes de asignarlo.");
            if (idsCuenta.Count == 0) return Resultado<List<CuentaUsuario>>.Error("Usuarios: elige al menos uno.");

            // Los usuarios que no cumplen se excluyen con su causa; los demás continúan
            var validos = new List<CuentaUsuario>();
            var excluidos = new List<string>();
            foreach (var cuenta in idsCuenta.Distinct().Select(id => datos.Usuarios.Buscar(id)))
            {
                string? causa = cuenta == null ? "Un usuario no existe." : RevisarRol(actor, cuenta, rol, validos);
                if (causa == null) validos.Add(cuenta!); else excluidos.Add(causa);
            }
            if (excluidos.Count > 0) bitacora.Registrar(actor, "Roles.AsignarUsuarios", rol.Nombre, string.Join(" ", excluidos), null, ControlBitacora.Rechazado);
            if (validos.Count == 0) return Resultado<List<CuentaUsuario>>.Error(excluidos);

            var cambios = validos.Select(c => new Cambio(datos.TitularDe(c), datos.Roles.Buscar(c.IdRol)?.Nombre ?? "Sin rol", rol.Nombre)).ToList();
            if (!confirmado && validos.Any(c => c.IdRol != "")) return Resultado<List<CuentaUsuario>>.Confirmar("Estos usuarios ya tienen un rol. Si continúas, se reemplaza y deben volver a iniciar sesión." + (excluidos.Count > 0 ? " No se incluyen: " + string.Join(" ", excluidos) : ""), cambios);

            foreach (var cuenta in validos)
            {
                cuenta.IdRol = rol.Id;
                cuenta.VersionSesion++;
            }
            datos.Usuarios.GuardarJuntos(validos, new());
            foreach (var (cuenta, cambio) in validos.Zip(cambios)) bitacora.Registrar(actor, "Roles.AsignarUsuarios", datos.TitularDe(cuenta), "Permisos: " + rol.Permisos, new[] { new Cambio("Rol", cambio.Anterior, cambio.Nuevo) });
            return Resultado<List<CuentaUsuario>>.Ok($"Rol {rol.Nombre} asignado a {string.Join(", ", validos.Select(datos.TitularDe))}." + (excluidos.Count > 0 ? " No se cambió: " + string.Join(" ", excluidos) : ""), validos);
        }
    }

    private string? RevisarRol(Actor actor, CuentaUsuario cuenta, Rol rol, List<CuentaUsuario> yaElegidas)
    {
        string titular = datos.TitularDe(cuenta), tipo = datos.TipoTitular(cuenta);
        if (cuenta.Estado == Catalogos.CuentaInactiva) return $"{titular}: su cuenta está Inactiva.";
        if (cuenta.IdRol == rol.Id) return $"{titular}: ya tiene ese rol.";
        if (Permisos.Incompatibles(rol.Permisos, tipo).Count > 0) return $"{titular}: el rol {rol.Nombre} no es compatible con un titular de tipo {tipo}.";
        if (cuenta.Id == actor.IdCuenta && Permisos.Lista(rol.Permisos).Any(p => !actor.Puede(p))) return $"{titular}: no puedes asignarte un rol con más permisos que los tuyos.";
        if (tipo == Catalogos.Supervisor && TieneAsignacion(cuenta.IdPersonal) && Permisos.MinimosSupervisor.Except(Permisos.Lista(rol.Permisos)).Any()) return $"{titular}: tiene una obra asignada y necesita permisos para procesar QR y registrar su asistencia.";
        if (!QuedaAdministrador(c => c.Id == cuenta.Id || yaElegidas.Any(y => y.Id == c.Id) ? rol.Permisos : datos.RolActivo(c)?.Permisos)) return $"{titular}: el sistema se quedaría sin administrador.";
        return null;
    }

    public bool TieneAsignacion(string idPersonal) => datos.Asignaciones.Filtrar(a => a.IdPersonal == idPersonal && reglas.Estado(a) != ReglasObra.Cerrada).Count > 0;

    /// <summary>true si, con los permisos indicados para cada cuenta, queda al menos una cuenta Activa que administre el sistema.</summary>
    public bool QuedaAdministrador(Func<CuentaUsuario, string?> permisosDe) =>
        datos.Usuarios.Filtrar(c => c.Estado == Catalogos.CuentaActiva).Any(c => permisosDe(c) is { } p && !Permisos.Administracion.Except(Permisos.Lista(p)).Any());

    // ---------------- RF-08.05 Actualizar ----------------
    public Resultado<CuentaUsuario> Actualizar(Actor actor, string idCuenta, DatosUsuario d, bool confirmado)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        d.Normalizar();
        lock (datos.Candado)
        {
            var actual = datos.Usuarios.Buscar(idCuenta);
            if (actual == null) return Resultado<CuentaUsuario>.Error("La cuenta no existe.");
            var nueva = datos.Usuarios.Buscar(idCuenta)!;
            nueva.Correo = Validar.NormalizarCorreo(d.Correo);
            var errores = Validar.Errores(RevisarCorreo(nueva.Correo, idCuenta));
            // Los datos del personal de obra solo se cambian en Personal (RF-04.02)
            if (actual.IdPersonal == "") { errores.AddRange(d.Revisar()); Copiar(d, nueva); }
            if (errores.Count > 0) return Resultado<CuentaUsuario>.Error(errores);

            var cambios = new Cambio[]
            {
                new("Correo", actual.Correo, nueva.Correo), new("Nombres", actual.Nombres, nueva.Nombres), new("Apellidos", actual.Apellidos, nueva.Apellidos),
                new("Tipo de documento", actual.TipoDocumento, nueva.TipoDocumento), new("Número de documento", actual.Documento, nueva.Documento), new("País emisor", actual.PaisDocumento, nueva.PaisDocumento),
                new("Teléfono", actual.Telefono, nueva.Telefono), new("Cargo", actual.Cargo, nueva.Cargo)
            }.Where(c => c.Anterior != c.Nuevo).ToList();
            if (cambios.Count == 0) return Resultado<CuentaUsuario>.Error("No hay cambios: modifica al menos un dato.");
            if (cambios.Any(c => c.Campo.Contains("documento") || c.Campo == "País emisor"))
            {
                if (Validar.Motivo(d.Motivo) is { } falta) return Resultado<CuentaUsuario>.Error(falta + " Es obligatorio al cambiar el documento.");
                if (datos.DocumentoOcupado(nueva.TipoDocumento, nueva.Documento, nueva.PaisDocumento, idCuenta) is { } titular) return Resultado<CuentaUsuario>.Error($"Número de documento: ya pertenece a {titular}.");
            }
            if (!confirmado) return Resultado<CuentaUsuario>.Confirmar($"Revisa los cambios de la cuenta de {datos.TitularDe(actual)} antes de guardarlos.", cambios);
            datos.Usuarios.Actualizar(nueva);
            bitacora.Registrar(actor, Accion, datos.TitularDe(nueva), "Actualización de cuenta." + (d.Motivo == "" ? "" : " Motivo: " + d.Motivo), cambios);
            return Resultado<CuentaUsuario>.Ok($"Cuenta de {datos.TitularDe(nueva)} actualizada.", nueva);
        }
    }

    // ---------------- RF-08.06 Desactivar ----------------
    public Resultado<CuentaUsuario> Desactivar(Actor actor, string idCuenta, string? motivo)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var c = datos.Usuarios.Buscar(idCuenta);
            if (c?.Estado != Catalogos.CuentaActiva) return Resultado<CuentaUsuario>.Error("La cuenta no existe o no está Activa.");
            if (Validar.Motivo(motivo) is { } falta) return Resultado<CuentaUsuario>.Error(falta);
            string titular = datos.TitularDe(c);
            if (!QuedaAdministrador(x => x.Id == c.Id ? null : datos.RolActivo(x)?.Permisos)) return bitacora.Rechazar<CuentaUsuario>(actor, Accion, titular, $"No se puede desactivar a {titular}: es la última cuenta administradora.");
            if (datos.TipoTitular(c) == Catalogos.Supervisor && datos.Asignaciones.Filtrar(a => a.IdPersonal == c.IdPersonal && reglas.Estado(a) == ReglasObra.Vigente).Count > 0)
                return bitacora.Rechazar<CuentaUsuario>(actor, Accion, titular, $"No se puede desactivar a {titular}: es Supervisor con una asignación vigente. Primero retíralo o reasígnalo.");
            c.Estado = Catalogos.CuentaInactiva;
            CerrarAccesos(c);
            datos.Usuarios.Actualizar(c);
            bitacora.Registrar(actor, Accion, titular, "Desactivación de cuenta. Motivo: " + Validar.Limpiar(motivo), new[] { new Cambio("Estado", Catalogos.CuentaActiva, c.Estado) });
            return Resultado<CuentaUsuario>.Ok($"Cuenta de {titular} desactivada. Sus sesiones se cerraron.", c);
        }
    }

    // ---------------- RF-08.07 Reactivar ----------------
    public Resultado<CuentaUsuario> Reactivar(Actor actor, string idCuenta, string? motivo)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var c = datos.Usuarios.Buscar(idCuenta);
            if (c?.Estado != Catalogos.CuentaInactiva) return Resultado<CuentaUsuario>.Error("La cuenta no existe o no está Inactiva.");
            if (Validar.Motivo(motivo) is { } falta) return Resultado<CuentaUsuario>.Error(falta);
            string titular = datos.TitularDe(c);
            string? causa = c.IdPersonal != "" && datos.Personal.Buscar(c.IdPersonal)?.Estado != "Activo" ? "su registro de personal está Inactivo"
                : datos.RolActivo(c) is not { } rol ? "no tiene un rol Activo"
                : Permisos.Incompatibles(rol.Permisos, datos.TipoTitular(c)).Count > 0 ? $"el rol {rol.Nombre} no es compatible con su tipo"
                : c.IdPersonal != "" && datos.Usuarios.Filtrar(u => u.Id != c.Id && u.IdPersonal == c.IdPersonal && u.Estado == Catalogos.CuentaActiva).Count > 0 ? "la persona ya tiene otra cuenta Activa" : null;
            if (causa != null) return bitacora.Rechazar<CuentaUsuario>(actor, Accion, titular, $"No se puede reactivar a {titular}: {causa}.");
            // Si nunca creó una contraseña, vuelve a quedar Pendiente de activación
            c.Estado = c.ClaveHash == "" ? Catalogos.CuentaPendiente : Catalogos.CuentaActiva;
            c.IntentosFallidos = 0;
            c.BloqueadaHasta = null;
            datos.Usuarios.Actualizar(c);
            bitacora.Registrar(actor, Accion, titular, "Reactivación de cuenta. Motivo: " + Validar.Limpiar(motivo), new[] { new Cambio("Estado", Catalogos.CuentaInactiva, c.Estado) });
            return Resultado<CuentaUsuario>.Ok($"Cuenta de {titular}: {c.Estado}. Conserva su contraseña y su rol; las sesiones anteriores no se restauran.", c);
        }
    }

    /// <summary>Termina el bloqueo por intentos fallidos antes de los 15 minutos (RNF-21).</summary>
    public Resultado<CuentaUsuario> Desbloquear(Actor actor, string idCuenta)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        lock (datos.Candado)
        {
            var c = datos.Usuarios.Buscar(idCuenta);
            if (!(c?.BloqueadaHasta > Reloj.Ahora)) return Resultado<CuentaUsuario>.Error("La cuenta no está bloqueada.");
            c!.IntentosFallidos = 0;
            c.BloqueadaHasta = null;
            datos.Usuarios.Actualizar(c);
            bitacora.Registrar(actor, Accion, datos.TitularDe(c), "Desbloqueo de cuenta.");
            return Resultado<CuentaUsuario>.Ok($"Cuenta de {datos.TitularDe(c)} desbloqueada.", c);
        }
    }

    // ---------------- RF-08.10 Consultar ----------------
    public Resultado<List<DetalleUsuario>> Consultar(Actor actor, string? nombre, string? correo, string? idRol, string? tipoTitular, string? estado)
    {
        if (bitacora.SinPermiso<List<DetalleUsuario>>(actor, Permisos.ConsultarUsuarios) is { } error) return error;
        var errores = Validar.Errores(
            Validar.FiltroNombre(nombre),
            Validar.FiltroTexto("Correo", correo, 254),
            string.IsNullOrEmpty(idRol) || datos.Roles.Buscar(idRol) != null ? null : "Rol: no existe.",
            string.IsNullOrEmpty(tipoTitular) ? null : Validar.Catalogo("Tipo de titular", tipoTitular, Catalogos.TiposPersonal.Append(Catalogos.Administrativo)),
            string.IsNullOrEmpty(estado) ? null : Validar.Catalogo("Estado", estado, Catalogos.EstadosCuenta));
        if (errores.Count > 0) return Resultado<List<DetalleUsuario>>.Error(errores);
        var lista = datos.Usuarios.Listar().Select(c =>
            {
                var rol = datos.Roles.Buscar(c.IdRol);
                return new DetalleUsuario(c, datos.TitularDe(c), datos.TipoTitular(c), rol?.Nombre ?? "Sin rol", Permisos.Lista(datos.RolActivo(c)?.Permisos ?? "").ToList());
            })
            .Where(x => Validar.Contiene(x.Titular, nombre) && x.Cuenta.Correo.Contains(Validar.NormalizarCorreo(correo)) && (string.IsNullOrEmpty(idRol) || x.Cuenta.IdRol == idRol)
                && (string.IsNullOrEmpty(tipoTitular) || x.TipoTitular == tipoTitular) && (string.IsNullOrEmpty(estado) || x.Cuenta.Estado == estado))
            .OrderBy(x => x.Titular).ToList();
        return Resultado<List<DetalleUsuario>>.Ok("", lista);
    }

    // ---------------- Foto del titular ----------------
    // Se guarda por persona: con el identificador de Personal o, si es administrativo, con el de su cuenta.
    private static string TitularFoto(CuentaUsuario c) => c.IdPersonal != "" ? c.IdPersonal : c.Id;

    /// <summary>Acepta el identificador de una cuenta o de una persona de obra.</summary>
    private string? TitularFoto(string? id) => datos.Usuarios.Buscar(id) is { } c ? TitularFoto(c) : datos.Personal.Buscar(id)?.Id;

    public Resultado<CuentaUsuario> GuardarFoto(Actor actor, string idCuenta, byte[]? contenido)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        if (datos.Usuarios.Buscar(idCuenta) is not { } cuenta) return Resultado<CuentaUsuario>.Error("La cuenta no existe.");
        if (ArchivoEvidencias.RevisarFoto(contenido) is { } falla) return Resultado<CuentaUsuario>.Error(falla);
        lock (datos.Candado) archivos.GuardarFoto(TitularFoto(cuenta), contenido!);
        bitacora.Registrar(actor, Accion, datos.TitularDe(cuenta), "Foto guardada.", null);
        return Resultado<CuentaUsuario>.Ok($"Foto de {datos.TitularDe(cuenta)} guardada.", cuenta);
    }

    public Resultado<CuentaUsuario> QuitarFoto(Actor actor, string idCuenta)
    {
        if (bitacora.SinPermiso<CuentaUsuario>(actor, Accion) is { } error) return error;
        if (datos.Usuarios.Buscar(idCuenta) is not { } cuenta || !archivos.TieneFoto(TitularFoto(cuenta))) return Resultado<CuentaUsuario>.Error("Esta persona no tiene una foto guardada.");
        lock (datos.Candado) archivos.QuitarFoto(TitularFoto(cuenta));
        bitacora.Registrar(actor, Accion, datos.TitularDe(cuenta), "Foto quitada.", null);
        return Resultado<CuentaUsuario>.Ok($"Se quitó la foto de {datos.TitularDe(cuenta)}.", cuenta);
    }

    public bool TieneFoto(string? id) => TitularFoto(id) is { } titular && archivos.TieneFoto(titular);

    /// <summary>La foto, si es la propia o si el rol permite consultar a otras personas.</summary>
    public byte[]? LeerFoto(Actor actor, string? id)
    {
        if (TitularFoto(id) is not { } titular) return null;
        bool propia = titular == actor.IdCuenta || titular == actor.IdPersonal;
        return propia || vePersonas.Any(actor.Puede) ? archivos.LeerFoto(titular) : null;
    }
    private static readonly string[] vePersonas = { Permisos.ConsultarUsuarios, Permisos.VerPersonal, Permisos.ConsultarQR, Permisos.ConsultarPersonal, Permisos.ConsultarObra, Permisos.ConsultarObras };

    /// <summary>Personal Activo que todavía no tiene cuenta.</summary>
    public List<PersonalObra> PersonalSinCuenta() => datos.Personal.Filtrar(p => p.Estado == "Activo" && datos.CuentaDe(p.Id) == null).OrderBy(p => p.NombreCompleto).ToList();
}

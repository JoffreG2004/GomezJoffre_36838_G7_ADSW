using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Archivos;
using SCA.Logica.Controles;
using SCA.Logica.Observador;
using SCA.Logica.Servicios;

namespace SCA.Logica.Fachada;

/// <summary>
/// FACHADA. Punto de entrada de las pantallas a la lógica del sistema: cada método pasa el pedido al control que corresponde.
/// El primer dato es el actor, y el control revisa sus permisos; la pantalla no decide qué está permitido.
/// </summary>
public class FachadaSCA
{
    private readonly Almacen datos;
    private readonly ReglasObra reglas;
    private readonly ControlBitacora bitacora;
    private readonly ControlAsistencia asistencia;              // CU-01
    private readonly ControlReportes reportes;                  // CU-02
    private readonly ControlQR qr;                              // CU-03
    private readonly ControlPersonal personal;                  // CU-04
    private readonly ControlObras obras;                        // CU-05
    private readonly ControlAcceso acceso;                      // CU-06
    private readonly ControlNovedades novedades;                // CU-07
    private readonly ControlUsuarios usuarios;                  // CU-08
    private readonly ControlRoles roles;                        // CU-08
    private readonly ControlHistorial historial;                // CU-09
    private readonly TableroSupervisor tablero = new();         // observador: últimos check-in
    private readonly ResumenCheckIn resumen = new();            // observador: conteo del día

    /// <summary>Recibe los servicios de datos, el correo y la carpeta de evidencias, y arma los controles.</summary>
    public FachadaSCA(Almacen datos, BuzonCorreo buzon, ArchivoEvidencias archivos)
    {
        this.datos = datos;
        reglas = new ReglasObra(datos);
        bitacora = new ControlBitacora(datos);
        asistencia = new ControlAsistencia(datos, reglas, bitacora);
        reportes = new ControlReportes(datos, reglas, bitacora);
        qr = new ControlQR(datos, bitacora);
        personal = new ControlPersonal(datos, reglas, bitacora);
        obras = new ControlObras(datos, reglas, bitacora);
        acceso = new ControlAcceso(datos, bitacora, buzon);
        novedades = new ControlNovedades(datos, reglas, bitacora, archivos);
        usuarios = new ControlUsuarios(datos, reglas, bitacora, acceso, buzon, archivos);
        roles = new ControlRoles(datos, bitacora, usuarios);
        historial = new ControlHistorial(datos, reglas, bitacora);

        // OBSERVER: los dos observadores se enteran de cada check-in
        asistencia.Suscribir(tablero);
        asistencia.Suscribir(resumen);
    }

    // Datos generales que usan varias pantallas
    public string OrigenDatos => datos.Personal.Origen;
    public string NombreDe(string idPersonal) => datos.NombreDe(idPersonal);
    public string NombreObra(string idObra) => reglas.NombreObra(idObra);
    public string TitularDe(string idCuenta) => datos.NombreCuenta(idCuenta);

    // CU-01 Asistencia
    public Resultado<MarcacionAsistencia> MarcarConQR(Actor actor, string idObra, string? token, Envio envio) => asistencia.MarcarConQR(actor, idObra, token, envio);
    public Resultado<MarcacionAsistencia> MarcarPorEnlace(Actor actor, Ubicacion? ubicacion, Envio envio) => asistencia.MarcarPorEnlace(actor, ubicacion, envio);
    public Resultado<MarcacionAsistencia> MarcarSupervisor(Actor actor, string idObra, Ubicacion? ubicacion, Envio envio) => asistencia.MarcarSupervisor(actor, idObra, ubicacion, envio);
    public List<SituacionMarcacion> Situacion(Actor actor) => asistencia.Situacion(actor);
    public DatosLocales ParaSinConexion(Actor actor) => asistencia.ParaSinConexion(actor);
    /// <summary>Últimos check-in de las obras donde el actor tiene una asignación vigente.</summary>
    public List<EventoCheckIn> UltimosCheckIn(Actor actor)
    {
        var obras = reglas.VigentesDe(actor.IdPersonal, Reloj.Ahora).Select(a => a.IdObra).ToList();
        return tablero.Ultimos().Where(e => obras.Contains(e.IdObra)).ToList();
    }
    public int UltimoCheckIn() => tablero.UltimoNumero();
    public (int Registrados, int NoRegistrados) ResumenCheckInDeHoy() => (resumen.Registrados, resumen.NoRegistrados);

    /// <summary>QR Activos de todas las obras, para mostrar sin cámara un registro correcto y uno rechazado (solo con ModoDemostracion).</summary>
    public List<(string Nombre, string Token)> QRParaDemostracion(Actor actor) => !actor.Puede(Permisos.ProcesarQR) ? new() : datos.CodigosQR.Listar().Where(q => q.Estado == "Activo")
        .Select(q => (datos.NombreDe(q.IdPersonal), q.Token)).OrderBy(x => x.Item1).ToList();

    // CU-02 Reportes
    public Resultado<Reporte> GenerarReporte(Actor actor, DateTime? desde, DateTime? hasta, string? idPersonal, string? tipo, string? idObra) => reportes.Generar(actor, desde, hasta, idPersonal, tipo, idObra);
    public Resultado<ArchivoGenerado> ExportarReporte(Actor actor, string? idReporte, string? formato) => reportes.Exportar(actor, idReporte, formato);

    // CU-03 Códigos QR
    public Resultado<List<EstadoQR>> ConsultarQR(Actor actor, string? nombre, string? estado = null) => qr.Consultar(actor, nombre, estado);
    public Resultado<EstadoQR> ConsultarQRDe(Actor actor, string? idPersonal) => qr.ConsultarUno(actor, idPersonal);
    public Dictionary<string, int> ContarQR(Actor actor) => qr.Contar(actor);
    public Resultado<EstadoQR> ConsultarQRPropio(Actor actor) => qr.ConsultarPropio(actor);
    public Resultado<CodigoQR> GenerarQR(Actor actor, string idPersonal) => qr.Generar(actor, idPersonal);
    public Resultado<CodigoQR> DesactivarQR(Actor actor, string idPersonal, string? motivo) => qr.Desactivar(actor, idPersonal, motivo);
    public Resultado<ArchivoGenerado> ExportarQR(Actor actor, string idPersonal, string? formato) => qr.Exportar(actor, idPersonal, formato);
    public Resultado<ArchivoGenerado> ExportarQRPropio(Actor actor, string? formato) => qr.ExportarPropio(actor, formato);

    // CU-04 Personal
    public Resultado<List<DetallePersona>> ConsultarPersonal(Actor actor, string? nombre = null, string? documento = null, string? tipo = null, string? cargo = null, string? idObra = null, string? estado = null) =>
        personal.Consultar(actor, nombre, documento, tipo, cargo, idObra, estado);
    public Resultado<PersonalObra> RegistrarPersonal(Actor actor, DatosPersona d) => personal.Registrar(actor, d);
    public Resultado<PersonalObra> ActualizarPersonal(Actor actor, string idPersonal, DatosPersona d, bool confirmado) => personal.Actualizar(actor, idPersonal, d, confirmado);
    public Resultado<PersonalObra> InactivarPersonal(Actor actor, string idPersonal, string? motivo) => personal.Inactivar(actor, idPersonal, motivo);
    public Resultado<PersonalObra> ReactivarPersonal(Actor actor, string idPersonal, string? motivo) => personal.Reactivar(actor, idPersonal, motivo);

    // CU-05 Obras y asignaciones
    public Resultado<List<DetalleObra>> ConsultarObras(Actor actor, string? nombre = null, DateTime? desde = null, DateTime? hasta = null, string? estado = null, bool? conSupervisor = null) =>
        obras.Consultar(actor, nombre, desde, hasta, estado, conSupervisor);
    public Resultado<List<DetalleAsignacion>> ConsultarAsignaciones(Actor actor, string? idPersonal = null, string? tipo = null, string? idObra = null, DateTime? desde = null, DateTime? hasta = null, string? estado = null) =>
        obras.ConsultarAsignaciones(actor, idPersonal, tipo, idObra, desde, hasta, estado);
    public Resultado<Obra> RegistrarObra(Actor actor, DatosObra d) => obras.Registrar(actor, d);
    public Resultado<Obra> ActualizarObra(Actor actor, string idObra, DatosObra d, bool confirmado) => obras.Actualizar(actor, idObra, d, confirmado);
    public Resultado<Obra> FinalizarObra(Actor actor, string idObra, bool confirmado) => obras.Finalizar(actor, idObra, confirmado);
    public Resultado<AsignacionObra> AsignarPersonal(Actor actor, string idObra, string idPersonal, DateTime? desde, DateTime? hasta, string? funcion) => obras.Asignar(actor, idObra, idPersonal, desde, hasta, funcion);
    public Resultado<AsignacionObra> ReasignarPersonal(Actor actor, string idAsignacion, string idObraDestino, DateTime? desde, string? funcion) => obras.Reasignar(actor, idAsignacion, idObraDestino, desde, funcion);
    public Resultado<AsignacionObra> RetirarPersonal(Actor actor, string idAsignacion, DateTime? fecha, string? motivo) => obras.Retirar(actor, idAsignacion, fecha, motivo);

    /// <summary>Personal Activo para los formularios de asignación (sin documentos).</summary>
    public List<PersonalObra> PersonalAsignable(Actor actor) => !actor.Puede(Permisos.AsignarPersonal) ? new() : datos.Personal.Filtrar(p => p.Estado == "Activo").OrderBy(p => p.NombreCompleto).ToList();

    // CU-06 Acceso
    public Resultado<CuentaUsuario> IniciarSesion(string? correo, string? clave) => acceso.IniciarSesion(correo, clave);
    public Actor? CrearActor(string? idCuenta) => acceso.CrearActor(idCuenta);
    public string SelloSesion(string? idCuenta) => acceso.SelloSesion(idCuenta);
    public string RolDe(string idCuenta) => datos.Roles.Buscar(datos.Usuarios.Buscar(idCuenta)?.IdRol)?.Nombre ?? "";
    public Resultado<bool> CambiarClave(Actor actor, string? actual, string? nueva, string? confirmacion) => acceso.CambiarClave(actor, actual, nueva, confirmacion);
    public Resultado<bool> SolicitarRecuperacion(string? correo, string urlBase) => acceso.SolicitarRecuperacion(correo, urlBase);
    public CuentaUsuario? BuscarPorToken(string? token) => acceso.BuscarPorToken(token);
    public Resultado<CuentaUsuario> DefinirClave(string? token, string? nueva, string? confirmacion) => acceso.DefinirClave(token, nueva, confirmacion);
    public bool Inicializar(string? correo, string urlBase) => acceso.Inicializar(correo, urlBase);

    // CU-07 Novedades y correcciones
    public Resultado<Novedad> ReportarNovedad(Actor actor, DatosNovedad d, List<ArchivoSubido> archivos) => novedades.Reportar(actor, d, archivos);
    public Resultado<Novedad> SolicitarCorreccion(Actor actor, DatosNovedad d, List<ArchivoSubido> archivos) => novedades.SolicitarCorreccion(actor, d, archivos);
    public Resultado<Novedad> DecidirNovedad(Actor actor, string idNovedad, string? decision, string? observacion) => novedades.Decidir(actor, idNovedad, decision, observacion);
    public Resultado<Jornada> DecidirAdicionales(Actor actor, string idJornada, string? decision, int? minutos, string? observacion) => novedades.DecidirAdicionales(actor, idJornada, decision, minutos, observacion);
    public List<DetalleNovedad> ListarNovedades(Actor actor, string? estado = null) => novedades.Listar(actor, estado);
    public List<Jornada> AdicionalesPendientes(Actor actor) => novedades.AdicionalesPendientes(actor);
    public Resultado<(Evidencia Datos, byte[] Contenido)> AbrirEvidencia(Actor actor, string idEvidencia) => novedades.AbrirEvidencia(actor, idEvidencia);
    public List<(PersonalObra Persona, string IdObra, string Obra)> PersonasAlcance(Actor actor) => novedades.PersonasAlcance(actor);
    public List<MarcacionAsistencia> MarcacionesCorregibles(Actor actor) => novedades.MarcacionesCorregibles(actor);

    // CU-08 Usuarios y roles
    public Resultado<List<DetalleUsuario>> ConsultarUsuarios(Actor actor, string? nombre = null, string? correo = null, string? idRol = null, string? tipoTitular = null, string? estado = null) =>
        usuarios.Consultar(actor, nombre, correo, idRol, tipoTitular, estado);
    public List<PersonalObra> PersonalSinCuenta(Actor actor) => actor.Puede(Permisos.GestionarUsuarios) ? usuarios.PersonalSinCuenta() : new();
    public Resultado<CuentaUsuario> RegistrarUsuario(Actor actor, DatosUsuario d, string urlBase) => usuarios.Registrar(actor, d, urlBase);
    public Resultado<CuentaUsuario> ReenviarActivacion(Actor actor, string idCuenta, string urlBase) => usuarios.ReenviarActivacion(actor, idCuenta, urlBase);
    public Resultado<List<CuentaUsuario>> AsignarRol(Actor actor, string idRol, List<string> idsCuenta, bool confirmado) => usuarios.AsignarRol(actor, idRol, idsCuenta, confirmado);
    public Resultado<CuentaUsuario> ActualizarUsuario(Actor actor, string idCuenta, DatosUsuario d, bool confirmado) => usuarios.Actualizar(actor, idCuenta, d, confirmado);
    public Resultado<CuentaUsuario> DesactivarUsuario(Actor actor, string idCuenta, string? motivo) => usuarios.Desactivar(actor, idCuenta, motivo);
    public Resultado<CuentaUsuario> ReactivarUsuario(Actor actor, string idCuenta, string? motivo) => usuarios.Reactivar(actor, idCuenta, motivo);
    public Resultado<CuentaUsuario> GuardarFoto(Actor actor, string idCuenta, byte[]? contenido) => usuarios.GuardarFoto(actor, idCuenta, contenido);
    public Resultado<CuentaUsuario> QuitarFoto(Actor actor, string idCuenta) => usuarios.QuitarFoto(actor, idCuenta);
    public bool TieneFoto(string? id) => usuarios.TieneFoto(id);
    public byte[]? LeerFoto(Actor actor, string? id) => usuarios.LeerFoto(actor, id);
    public Resultado<CuentaUsuario> DesbloquearUsuario(Actor actor, string idCuenta) => usuarios.Desbloquear(actor, idCuenta);
    public Resultado<List<DetalleRol>> ConsultarRoles(Actor actor, string? nombre = null, string? estado = null) => roles.Consultar(actor, nombre, estado);
    public Resultado<Rol> CrearRol(Actor actor, string? nombre, string? descripcion) => roles.Crear(actor, nombre, descripcion);
    public Resultado<Rol> ActualizarRol(Actor actor, string idRol, string? nombre, string? descripcion, bool confirmado) => roles.Actualizar(actor, idRol, nombre, descripcion, confirmado);
    public Resultado<Rol> AsignarPermisos(Actor actor, string idRol, List<string> claves) => roles.AsignarPermisos(actor, idRol, claves);
    public Resultado<Rol> DesactivarRol(Actor actor, string idRol, string? motivo) => roles.Desactivar(actor, idRol, motivo);

    // CU-09 Historial y bitácora
    public Resultado<List<DetalleJornada>> ConsultarAsistenciaPropia(Actor actor, DateTime? desde, DateTime? hasta, string? estado) => historial.ConsultarPropia(actor, desde, hasta, estado);
    public Resultado<List<DetalleJornada>> ConsultarAsistenciaPersonal(Actor actor, FiltroHistorial filtro) => historial.ConsultarPersonal(actor, filtro);
    public List<(string Id, string Nombre)> ObrasFiltro(Actor actor) => historial.Obras(actor);
    public List<PersonalObra> PersonasFiltro(Actor actor) => historial.Personas(actor);
    public List<(string IdHorario, string Texto)> HorariosFiltro(Actor actor) => historial.Horarios(actor);
    public List<Jornada> JornadasDeHoy(Actor actor) => historial.DeHoy(actor);
    public List<Puntaje> Ranking() => historial.Ranking();
    public Resultado<List<EventoBitacora>> ConsultarBitacora(Actor actor, DateTime? desde, DateTime? hasta, string? accion, string? texto, string? resultado) => bitacora.Consultar(actor, desde, hasta, accion, texto, resultado);
}

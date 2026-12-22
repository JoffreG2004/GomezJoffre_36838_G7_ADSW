using SCA.Datos.Entidades;
using SCA.Logica.Controles;
using SCA.Logica.Observador;
using SCA.Logica.Servicios;

namespace SCA.Logica.Fachada;

/// <summary>
/// Punto de entrada de las pantallas a la lógica del sistema.
/// Cada método pasa el pedido al control que corresponde.
/// </summary>
public class FachadaSCA
{
    private readonly ControlAsistencia asistencia;          
    private readonly ControlReportes reportes;              
    private readonly ControlQR qr;                          
    private readonly ControlPersonal personal;              
    private readonly ControlObras obras;                    
    private readonly ControlAcceso acceso;                  
    private readonly ControlNovedades novedades;            
    private readonly ControlUsuariosRoles usuariosRoles;    
    private readonly ControlHistorial historial;            
    private readonly Servicio<PersonalObra> servicioPersonal;
    private readonly Servicio<Obra> servicioObras;
    private readonly TableroSupervisor tablero = new();      // últimos check-in
    private readonly ResumenCheckIn resumen = new();         // conteo del día

    /// <summary>Recibe un servicio por cada tipo de dato y arma los controles.</summary>
    public FachadaSCA(Servicio<PersonalObra> sPersonal, Servicio<Obra> sObras, Servicio<AsignacionObra> sAsignaciones,
        Servicio<CodigoQR> sQR, Servicio<MarcacionAsistencia> sMarcaciones, Servicio<Novedad> sNovedades,
        Servicio<CuentaUsuario> sUsuarios, Servicio<Rol> sRoles, BuzonCorreo buzon)
    {
        servicioPersonal = sPersonal;
        servicioObras = sObras;
        asistencia = new ControlAsistencia(sQR, sPersonal, sAsignaciones, sObras, sMarcaciones);
        reportes = new ControlReportes(sMarcaciones, sPersonal);
        qr = new ControlQR(sQR, sPersonal);
        personal = new ControlPersonal(sPersonal);
        obras = new ControlObras(sObras, sAsignaciones, sPersonal, sMarcaciones, sNovedades);
        acceso = new ControlAcceso(sUsuarios, sRoles, buzon);
        novedades = new ControlNovedades(sNovedades, sPersonal, sMarcaciones, sAsignaciones);
        usuariosRoles = new ControlUsuariosRoles(sUsuarios, sRoles, acceso);
        historial = new ControlHistorial(sMarcaciones, sPersonal);

        // Avisos de cada check-in
        asistencia.Suscribir(tablero);
        asistencia.Suscribir(resumen);
    }

    // Datos generales que usan varias pantallas
    public string OrigenDatos => servicioPersonal.Origen;
    public PersonalObra? BuscarPersona(string idPersonal) => servicioPersonal.Buscar(idPersonal);
    public string NombreDe(string idPersonal) => servicioPersonal.Buscar(idPersonal)?.Nombres ?? idPersonal;
    public string NombreObra(string idObra) => servicioObras.Buscar(idObra)?.Nombre ?? idObra;

    // Asistencia
    public Resultado<MarcacionAsistencia> RegistrarAsistencia(string token) => asistencia.RegistrarConQR(token);
    public Resultado<MarcacionAsistencia> RegistrarPorUbicacion(string idPersonal, double latitud, double longitud) =>
        asistencia.RegistrarPorUbicacion(idPersonal, latitud, longitud);
    public Resultado<MarcacionAsistencia> RegistrarPorSupervisor(string idSupervisor, string idColaborador) =>
        asistencia.RegistrarPorSupervisor(idSupervisor, idColaborador);
    public Obra? ObraVigenteDe(string idPersonal) => obras.ObraVigenteDe(idPersonal);
    public List<MarcacionAsistencia> MarcacionesDeHoy(string idPersonal) => asistencia.MarcacionesDeHoy(idPersonal);
    public List<EventoCheckIn> UltimosCheckIn() => tablero.Ultimos();
    public int UltimoCheckIn() => tablero.UltimoNumero();
    public (int Registrados, int NoRegistrados) ResumenCheckInDeHoy() =>
        (resumen.Registrados, resumen.NoRegistrados);

    // Reportes
    public Resultado<List<FilaReporte>> GenerarReporte(DateTime desde, DateTime hasta) => reportes.Generar(desde, hasta);
    public byte[] ExportarReporte(List<FilaReporte> filas, DateTime desde, DateTime hasta) => reportes.ExportarExcel(filas, desde, hasta);

    // Códigos QR
    public List<CodigoQR> ListarQR() => qr.Listar();
    public CodigoQR? QRActivo(string idPersonal) => qr.BuscarActivo(idPersonal);
    public Resultado<CodigoQR> GenerarQR(string idPersonal) => qr.Generar(idPersonal);
    public Resultado<CodigoQR> DesactivarQR(string idQR) => qr.Desactivar(idQR);

    // Personal
    public List<PersonalObra> ListarPersonal() => personal.Listar();
    public Resultado<PersonalObra> RegistrarPersonal(string nombres, string documento, string tipo, string funcion) =>
        personal.Registrar(nombres, documento, tipo, funcion);
    public Resultado<PersonalObra> ActualizarPersonal(string idPersonal, string nombres, string documento, string funcion) =>
        personal.Actualizar(idPersonal, nombres, documento, funcion);
    public Resultado<PersonalObra> CambiarEstadoPersonal(string idPersonal) => personal.CambiarEstado(idPersonal);

    // Obras
    public List<Obra> ListarObras() => obras.ListarObras();
    public List<AsignacionObra> ListarAsignaciones() => obras.ListarAsignaciones();
    public Resultado<Obra> RegistrarObra(string nombre, string ubicacion, string horaEntrada, double latitud = 0, double longitud = 0) =>
        obras.RegistrarObra(nombre, ubicacion, horaEntrada, latitud, longitud);
    public Resultado<Obra> ActualizarObra(string idObra, string nombre, string ubicacion, string horaEntrada, DateTime rigeDesde, double latitud, double longitud) =>
        obras.ActualizarObra(idObra, nombre, ubicacion, horaEntrada, rigeDesde, latitud, longitud);
    public Resultado<Obra> FinalizarObra(string idObra) => obras.FinalizarObra(idObra);
    public List<AsignacionObra> ListarRetiros() => obras.ListarRetiros();
    public Resultado<AsignacionObra> AsignarPersonal(string idPersonal, string idObra) => obras.Asignar(idPersonal, idObra);
    public Resultado<AsignacionObra> ReasignarPersonal(string idAsignacion, string idObraNueva) => obras.Reasignar(idAsignacion, idObraNueva);
    public Resultado<AsignacionObra> RetirarAsignacion(string idAsignacion, DateTime fechaRetiro, string motivo) => obras.Retirar(idAsignacion, fechaRetiro, motivo);

    // Acceso
    public Resultado<CuentaUsuario> IniciarSesion(string correo, string clave) => acceso.IniciarSesion(correo, clave);
    public Resultado<bool> CambiarContrasena(string idUsuario, string actual, string nueva) => acceso.CambiarContrasena(idUsuario, actual, nueva);
    public CuentaUsuario? BuscarCuenta(string idUsuario) => acceso.BuscarCuenta(idUsuario);
    public Resultado<bool> SolicitarRecuperacion(string correo, string urlBase) => acceso.SolicitarRecuperacion(correo, urlBase);
    public CuentaUsuario? BuscarCuentaPorToken(string? token) => acceso.BuscarPorToken(token);
    public Resultado<CuentaUsuario> DefinirClave(string token, string nueva, string confirmacion) => acceso.DefinirClave(token, nueva, confirmacion);

    // Novedades
    public List<Novedad> ListarNovedades() => novedades.Listar();
    public List<MarcacionAsistencia> MarcacionesCorregibles() => novedades.MarcacionesCorregibles();
    public Resultado<Novedad> ReportarNovedad(string idPersonal, string tipo, string descripcion,
        string? idMarcacion = null, string? tipoMarcacion = null, DateTime? fechaHora = null) =>
        novedades.Reportar(idPersonal, tipo, descripcion, idMarcacion, tipoMarcacion, fechaHora);
    public Resultado<Novedad> DecidirNovedad(string idNovedad, bool aprobar, string? observacion) => novedades.Decidir(idNovedad, aprobar, observacion);

    // Usuarios y roles
    public List<CuentaUsuario> ListarUsuarios() => usuariosRoles.ListarUsuarios();
    public List<Rol> ListarRoles() => usuariosRoles.ListarRoles();
    public Rol? RolPorNombre(string nombre) => usuariosRoles.ListarRoles().FirstOrDefault(r => r.Nombre == nombre);
    public Resultado<CuentaUsuario> RegistrarUsuario(string correo, string rol, string idPersonal, string titular, string urlBase) =>
        usuariosRoles.RegistrarUsuario(correo, rol, idPersonal, titular, urlBase);
    public Resultado<CuentaUsuario> ActualizarUsuario(string idUsuario, string correo, string titular, string? rol = null,
        bool confirmaCambioRol = false, string? idUsuarioSesion = null) =>
        usuariosRoles.ActualizarUsuario(idUsuario, correo, titular, rol, confirmaCambioRol, idUsuarioSesion);
    public Resultado<CuentaUsuario> CambiarEstadoUsuario(string idUsuario) => usuariosRoles.CambiarEstado(idUsuario);
    public Resultado<CuentaUsuario> ReenviarActivacion(string idUsuario, string urlBase) => usuariosRoles.ReenviarActivacion(idUsuario, urlBase);
    public Resultado<Rol> CrearRol(string nombre, string descripcion) => usuariosRoles.CrearRol(nombre, descripcion);
    public Resultado<Rol> ActualizarRol(string idRol, string nombre, string descripcion) => usuariosRoles.ActualizarRol(idRol, nombre, descripcion);
    public Resultado<Rol> CambiarEstadoRol(string idRol, string motivo) => usuariosRoles.CambiarEstadoRol(idRol, motivo);
    public Resultado<Rol> ActualizarPermisos(string idRol, IEnumerable<string> pantallas, string? idRolSesion) =>
        usuariosRoles.ActualizarPermisos(idRol, pantallas, idRolSesion);

    /// <summary>
    /// Sello de una sesión: contraseña, rol y permisos del rol. Si alguno cambia (recuperación de clave RF-06.04,
    /// cambio de rol RF-08.02 o de permisos RF-08.04), el sello ya no coincide y la sesión abierta se cierra.
    /// </summary>
    public string SelloSesion(CuentaUsuario cuenta)
    {
        var rol = RolPorNombre(cuenta.Rol);
        return cuenta.ClaveHash + "|" + rol?.Id + "|" + rol?.Pantallas;
    }

    // Historial
    public List<MarcacionAsistencia> ConsultarHistorial(string? idPersonal, DateTime? fecha) => historial.Consultar(idPersonal, fecha);
    public List<Puntaje> Ranking() => historial.Ranking();
    public string UltimaMarcacionId() => historial.UltimaMarcacionId();
}

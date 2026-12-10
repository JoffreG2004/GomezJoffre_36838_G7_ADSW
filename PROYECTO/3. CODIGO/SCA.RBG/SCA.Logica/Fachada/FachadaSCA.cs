using SCA.Datos.Entidades;
using SCA.Logica.Controles;
using SCA.Logica.Observador;
using SCA.Logica.Servicios;

namespace SCA.Logica.Fachada;

/// <summary>
/// FACHADA.
/// Es la única puerta entre la capa de presentación y la capa de lógica.
/// Las pantallas solo conocen esta clase: no saben qué control resuelve cada pedido
/// ni de dónde salen los datos. Cada método solo delega al control del caso de uso.
/// </summary>
public class FachadaSCA
{
    private readonly ControlAsistencia asistencia;          // CU-01
    private readonly ControlReportes reportes;              // CU-02
    private readonly ControlQR qr;                          // CU-03
    private readonly ControlPersonal personal;              // CU-04
    private readonly ControlObras obras;                    // CU-05
    private readonly ControlAcceso acceso;                  // CU-06
    private readonly ControlNovedades novedades;            // CU-07
    private readonly ControlUsuariosRoles usuariosRoles;    // CU-08
    private readonly ControlHistorial historial;            // CU-09
    private readonly Servicio<PersonalObra> servicioPersonal;
    private readonly Servicio<Obra> servicioObras;
    private readonly TableroSupervisor tablero = new();      // OBSERVER - observador 1
    private readonly ResumenCheckIn resumen = new();         // OBSERVER - observador 2

    /// <summary>Recibe un servicio (lado abstracción del Bridge) por cada tipo de dato y arma los controles.</summary>
    public FachadaSCA(Servicio<PersonalObra> sPersonal, Servicio<Obra> sObras, Servicio<AsignacionObra> sAsignaciones,
        Servicio<CodigoQR> sQR, Servicio<MarcacionAsistencia> sMarcaciones, Servicio<Novedad> sNovedades,
        Servicio<CuentaUsuario> sUsuarios, Servicio<Rol> sRoles)
    {
        servicioPersonal = sPersonal;
        servicioObras = sObras;
        asistencia = new ControlAsistencia(sQR, sPersonal, sAsignaciones, sObras, sMarcaciones);
        reportes = new ControlReportes(sMarcaciones, sPersonal);
        qr = new ControlQR(sQR, sPersonal);
        personal = new ControlPersonal(sPersonal);
        obras = new ControlObras(sObras, sAsignaciones, sPersonal);
        acceso = new ControlAcceso(sUsuarios);
        novedades = new ControlNovedades(sNovedades, sPersonal);
        usuariosRoles = new ControlUsuariosRoles(sUsuarios, sRoles);
        historial = new ControlHistorial(sMarcaciones, sPersonal);

        // OBSERVER: los observadores se suscriben al check-in (sujeto).
        asistencia.Suscribir(tablero);
        asistencia.Suscribir(resumen);
    }

    // Datos generales que usan varias pantallas
    public string OrigenDatos => servicioPersonal.Origen;
    public string NombreDe(string idPersonal) => servicioPersonal.Buscar(idPersonal)?.Nombres ?? idPersonal;
    public string NombreObra(string idObra) => servicioObras.Buscar(idObra)?.Nombre ?? idObra;

    // CU-01 Registrar asistencia
    public Resultado<MarcacionAsistencia> RegistrarAsistencia(string token) => asistencia.RegistrarConQR(token);
    public List<MarcacionAsistencia> MarcacionesDeHoy(string idPersonal) => asistencia.MarcacionesDeHoy(idPersonal);
    public List<EventoCheckIn> UltimosCheckIn() => tablero.Ultimos();
    public int UltimoCheckIn() => tablero.UltimoNumero();
    public (int Registrados, int NoRegistrados) ResumenCheckInDeHoy() =>
        (resumen.Registrados, resumen.NoRegistrados);

    // CU-02 Generar reportes de horas
    public Resultado<List<FilaReporte>> GenerarReporte(DateTime desde, DateTime hasta) => reportes.Generar(desde, hasta);
    public byte[] ExportarReporte(List<FilaReporte> filas, DateTime desde, DateTime hasta) => reportes.ExportarExcel(filas, desde, hasta);

    // CU-03 Gestionar códigos QR
    public List<CodigoQR> ListarQR() => qr.Listar();
    public CodigoQR? QRActivo(string idPersonal) => qr.BuscarActivo(idPersonal);
    public Resultado<CodigoQR> GenerarQR(string idPersonal) => qr.Generar(idPersonal);
    public Resultado<CodigoQR> DesactivarQR(string idQR) => qr.Desactivar(idQR);

    // CU-04 Gestionar personal de obra
    public List<PersonalObra> ListarPersonal() => personal.Listar();
    public Resultado<PersonalObra> RegistrarPersonal(string nombres, string documento, string tipo, string funcion) =>
        personal.Registrar(nombres, documento, tipo, funcion);
    public Resultado<PersonalObra> CambiarEstadoPersonal(string idPersonal) => personal.CambiarEstado(idPersonal);

    // CU-05 Gestionar obras y asignaciones
    public List<Obra> ListarObras() => obras.ListarObras();
    public List<AsignacionObra> ListarAsignaciones() => obras.ListarAsignaciones();
    public Resultado<Obra> RegistrarObra(string nombre, string ubicacion, string horaEntrada) => obras.RegistrarObra(nombre, ubicacion, horaEntrada);
    public Resultado<Obra> FinalizarObra(string idObra) => obras.FinalizarObra(idObra);
    public Resultado<AsignacionObra> AsignarPersonal(string idPersonal, string idObra) => obras.Asignar(idPersonal, idObra);
    public Resultado<AsignacionObra> RetirarAsignacion(string idAsignacion) => obras.Retirar(idAsignacion);

    // CU-06 Acceder al sistema
    public Resultado<CuentaUsuario> IniciarSesion(string correo, string clave) => acceso.IniciarSesion(correo, clave);
    public Resultado<bool> CambiarContrasena(string idUsuario, string actual, string nueva) => acceso.CambiarContrasena(idUsuario, actual, nueva);

    // CU-07 Gestionar novedades y correcciones
    public List<Novedad> ListarNovedades() => novedades.Listar();
    public Resultado<Novedad> ReportarNovedad(string idPersonal, string tipo, string descripcion) => novedades.Reportar(idPersonal, tipo, descripcion);
    public Resultado<Novedad> DecidirNovedad(string idNovedad, bool aprobar) => novedades.Decidir(idNovedad, aprobar);

    // CU-08 Gestionar usuarios y roles
    public List<CuentaUsuario> ListarUsuarios() => usuariosRoles.ListarUsuarios();
    public List<Rol> ListarRoles() => usuariosRoles.ListarRoles();
    public Resultado<CuentaUsuario> RegistrarUsuario(string correo, string rol, string idPersonal) => usuariosRoles.RegistrarUsuario(correo, rol, idPersonal);
    public Resultado<CuentaUsuario> CambiarEstadoUsuario(string idUsuario) => usuariosRoles.CambiarEstado(idUsuario);
    public Resultado<Rol> CrearRol(string nombre, string descripcion) => usuariosRoles.CrearRol(nombre, descripcion);

    // CU-09 Consultar asistencia e historial
    public List<MarcacionAsistencia> ConsultarHistorial(string? idPersonal, DateTime? fecha) => historial.Consultar(idPersonal, fecha);
    public List<Puntaje> Ranking() => historial.Ranking();
    public string UltimaMarcacionId() => historial.UltimaMarcacionId();
}

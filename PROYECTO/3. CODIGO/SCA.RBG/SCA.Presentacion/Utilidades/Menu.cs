using SCA.Logica;

namespace SCA.Presentacion.Utilidades;

/// <summary>Opciones del sistema y el permiso que muestra cada una (basta con uno). Solo se ven las que el rol concede.</summary>
public static class Menu
{
    public static readonly (string Ruta, string Nombre, string Detalle, string[] Permisos)[] Opciones =
    {
        ("/", "Inicio", "Resumen del día", Array.Empty<string>()),
        ("/Asistencia", "Escanear QR", "Registrar a los colaboradores", new[] { Permisos.ProcesarQR }),
        ("/Marcar", "Marcar asistencia", "Registrar mi asistencia", new[] { Permisos.MarcarEnlace, Permisos.MarcarSupervisor }),
        ("/Historial", "Historial", "Consultar asistencia", new[] { Permisos.ConsultarPropia, Permisos.ConsultarObra, Permisos.ConsultarPersonal }),
        ("/Novedades", "Novedades", "Novedades y correcciones", new[] { Permisos.ReportarNovedad, Permisos.ValidarNovedades }),
        ("/MiQR", "Mi código QR", "Ver y descargar mi QR", new[] { Permisos.VerQRPropio }),
        ("/Reportes", "Reportes", "Horas para nómina", new[] { Permisos.GenerarReporte }),
        ("/CodigosQR", "Códigos QR", "QR de los colaboradores", new[] { Permisos.ConsultarQR }),
        ("/Personal", "Personal", "Personal de obra", new[] { Permisos.VerPersonal }),
        ("/Obras", "Obras", "Obras, horarios y perímetros", new[] { Permisos.ConsultarObras }),
        ("/Asignaciones", "Asignaciones", "Personal en cada obra", new[] { Permisos.ConsultarObras }),
        ("/Usuarios", "Usuarios", "Cuentas de acceso", new[] { Permisos.ConsultarUsuarios }),
        ("/Roles", "Roles", "Roles y permisos", new[] { Permisos.ConsultarRoles }),
        ("/Bitacora", "Bitácora", "Operaciones registradas", new[] { Permisos.ConsultarBitacora }),
    };

    public static IEnumerable<(string Ruta, string Nombre, string Detalle, string[] Permisos)> De(Actor actor) =>
        Opciones.Where(o => o.Permisos.Length == 0 || o.Permisos.Any(actor.Puede));
}

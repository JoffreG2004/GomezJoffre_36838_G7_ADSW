namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Qué pantallas puede abrir cada rol. Los permisos se guardan en el propio rol (campo Pantallas)
/// y el Gerente General los cambia desde Usuarios y roles (RF-08.04).
/// PaginaBase lo revisa antes de cada pedido y el menú solo muestra lo permitido.
/// </summary>
public static class Permisos
{
    // Ids de los roles iniciales, para las reglas de negocio que dependen del actor.
    public const string Gerente = "ROL-001";       // Gerente General
    public const string Logistica = "ROL-002";     // Jefe de Logística
    public const string Contable = "ROL-003";      // Asistente contable
    public const string Supervisor = "ROL-004";    // Supervisor de obra
    public const string Colaborador = "ROL-005";   // Colaborador

    /// <summary>Pantallas que se pueden dar o quitar a un rol. Dashboard, contraseña e historial son para todos.</summary>
    public static readonly (string Ruta, string Nombre)[] Catalogo =
    {
        ("/Asistencia", "Escaneo QR y registro por Supervisor (CU-01)"),
        ("/Marcar", "Marcar asistencia por ubicación (CU-01)"),
        ("/Reportes", "Reportes de horas (CU-02)"),
        ("/CodigosQR", "Gestión de códigos QR (CU-03)"),
        ("/MiQR", "Mi código QR (CU-03)"),
        ("/Personal", "Personal de obra (CU-04)"),
        ("/Obras", "Obras y asignaciones (CU-05)"),
        ("/Novedades", "Novedades y correcciones (CU-07)"),
        ("/Usuarios", "Usuarios, roles y permisos (CU-08)"),
    };

    /// <summary>
    /// true si con esas pantallas (las del rol de la sesión, separadas por coma) se puede abrir la ruta.
    /// Las rutas que no están en el catálogo son para todos.
    /// </summary>
    public static bool Puede(string? pantallas, string ruta)
    {
        var clave = Catalogo.Select(c => c.Ruta)
                            .FirstOrDefault(r => ruta.StartsWith(r, StringComparison.OrdinalIgnoreCase));
        if (clave == null) return true;
        return (pantallas ?? "").Split(',').Contains(clave, StringComparer.OrdinalIgnoreCase);
    }
}

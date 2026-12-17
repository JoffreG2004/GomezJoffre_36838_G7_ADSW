namespace SCA.Presentacion.Utilidades;

/// <summary>
/// Qué pantallas puede abrir cada rol, según los actores del SRS.
/// PaginaBase lo revisa antes de cada pedido y el menú solo muestra lo permitido.
/// Se usa el Id del rol (no el nombre), así el nombre se puede cambiar (RF-08.08) sin perder los permisos.
/// </summary>
public static class Permisos
{
    public const string Gerente = "ROL-001";       // Gerente General
    public const string Logistica = "ROL-002";     // Jefe de Logística
    public const string Contable = "ROL-003";      // Asistente contable
    public const string Supervisor = "ROL-004";    // Supervisor de obra
    public const string Colaborador = "ROL-005";   // Colaborador

    private static readonly Dictionary<string, string[]> pantallas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/Asistencia"] = new[] { Gerente, Supervisor },                 // CU-01 por QR y por Supervisor
        ["/Marcar"] = new[] { Colaborador },                             // CU-01 por ubicación
        ["/Reportes"] = new[] { Gerente, Contable },                     // CU-02
        ["/CodigosQR"] = new[] { Gerente },                              // CU-03
        ["/Personal"] = new[] { Gerente },                               // CU-04
        ["/Obras"] = new[] { Gerente, Logistica },                       // CU-05
        ["/Novedades"] = new[] { Gerente, Supervisor, Colaborador },     // CU-07
        ["/Usuarios"] = new[] { Gerente },                               // CU-08
        // Dashboard, CU-06 (contraseña) y CU-09 (historial) los usan todos los roles.
    };

    /// <summary>true si el rol puede abrir la pantalla. Las pantallas que no están en la lista son para todos.</summary>
    public static bool Puede(string? idRol, string ruta)
    {
        var clave = pantallas.Keys.FirstOrDefault(r => ruta.StartsWith(r, StringComparison.OrdinalIgnoreCase));
        return clave == null || (idRol != null && pantallas[clave].Contains(idRol));
    }
}

namespace SCA.Datos;

/// <summary>
/// Hora del sistema en la zona America/Guayaquil, sin importar la zona de la computadora.
/// Todas las fechas que genera el sistema salen de aquí (ANX-DATOS).
/// </summary>
public static class Reloj
{
    private static readonly TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("America/Guayaquil");

    /// <summary>De dónde sale la hora. Solo se cambia en las pruebas, para simular otra fecha.</summary>
    public static Func<DateTime> Fuente { get; set; } = () => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zona).DateTime;

    public static DateTime Ahora => Fuente();
    public static DateTime Hoy => Fuente().Date;

    /// <summary>Fecha y hora ISO 8601 con zona: AAAA-MM-DDThh:mm:ss-05:00 (25 caracteres).</summary>
    public static string Iso(DateTime fecha) => fecha.ToString("yyyy-MM-dd'T'HH:mm:ss") + "-05:00";

    /// <summary>Convierte una fecha enviada por el navegador (con su zona) a la hora de Guayaquil.</summary>
    public static DateTime DesdeNavegador(DateTimeOffset fecha) => TimeZoneInfo.ConvertTime(fecha, zona).DateTime;
}

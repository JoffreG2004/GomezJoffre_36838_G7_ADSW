namespace SCA.Datos.Entidades;

/// <summary>
/// Una marcación de la jornada. La original nunca se modifica: una corrección aprobada
/// agrega otra marcación en estado Ajustada que apunta a la original (RF-07.03).
/// </summary>
public class MarcacionAsistencia : IEntidad
{
    public string Id { get; set; } = "";
    public string IdJornada { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public string Tipo { get; set; } = "";                      // Entrada, Salida al descanso, Regreso del descanso o Salida final
    public DateTime FechaHora { get; set; }
    public string Modalidad { get; set; } = "";                 // QR por Supervisor, Enlace personal o Cuenta autenticada del Supervisor
    public string Estado { get; set; } = "Registrada";          // Registrada, Sincronizada o Ajustada
    public string Origen { get; set; } = "En línea";            // En línea, Sin conexión o Corrección
    public string IdResponsable { get; set; } = "";             // cuenta que registró la marcación
    public DateTime FechaRegistro { get; set; }                 // cuándo llegó al servidor
    public string ResultadoUbicacion { get; set; } = "";        // Validada o Fuera del radio (vacío en QR)
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public double? Precision { get; set; }                      // metros
    public DateTime? FechaUbicacion { get; set; }
    public string IdMarcacionOriginal { get; set; } = "";       // solo en ajustes
    public string IdNovedad { get; set; } = "";                 // corrección que creó el ajuste
    public int Puntos { get; set; }                             // parte gamificada
}

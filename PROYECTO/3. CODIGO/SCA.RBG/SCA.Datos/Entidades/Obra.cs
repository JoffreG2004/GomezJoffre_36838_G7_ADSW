namespace SCA.Datos.Entidades;

/// <summary>Obra registrada por el Jefe de Logística.</summary>
public class Obra : IEntidad
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public string HoraEntrada { get; set; } = "07:00";          // horario vigente de entrada
    public string Estado { get; set; } = "Activa";              // Activa o Finalizada
    public double Latitud { get; set; }                         // ubicación de la obra, para marcar por ubicación
    public double Longitud { get; set; }                        // 0 y 0 = la obra aún no tiene ubicación
    public string HoraAnterior { get; set; } = "";              // horario que rige antes de HorarioDesde (RF-05.03)
    public DateTime HorarioDesde { get; set; } = DateTime.MinValue;  // desde qué día rige HoraEntrada
}

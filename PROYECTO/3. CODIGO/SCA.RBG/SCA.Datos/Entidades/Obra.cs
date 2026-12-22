namespace SCA.Datos.Entidades;

/// <summary>
/// Obra registrada por el Jefe de Logística (RF-05). Lo que puede cambiar con el tiempo
/// (nombre, dirección, fecha final y perímetro) está en ConfiguracionObra, con versiones.
/// </summary>
public class Obra : IEntidad
{
    public string Id { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public string Estado { get; set; } = "Activa";              // Activa o Finalizada
    public DateTime? FechaFinalizacion { get; set; }            // cuándo se finalizó
}

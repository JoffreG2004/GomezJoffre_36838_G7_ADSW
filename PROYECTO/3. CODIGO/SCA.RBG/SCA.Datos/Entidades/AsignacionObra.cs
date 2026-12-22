namespace SCA.Datos.Entidades;

/// <summary>Relación entre una persona y la obra donde trabaja .</summary>
public class AsignacionObra : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public string Estado { get; set; } = "Vigente";             // Vigente o Retirada
    public DateTime FechaRetiro { get; set; } = DateTime.MinValue;   // último día en la obra (RF-05.05)
    public string Motivo { get; set; } = "";                    // motivo del retiro o de la reasignación
}

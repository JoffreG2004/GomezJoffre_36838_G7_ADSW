namespace SCA.Datos.Entidades;

/// <summary>Relación entre una persona y la obra donde trabaja (CU-05).</summary>
public class AsignacionObra : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public string Estado { get; set; } = "Vigente";             // Vigente o Retirada
}

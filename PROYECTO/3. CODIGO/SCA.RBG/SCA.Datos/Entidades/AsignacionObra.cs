namespace SCA.Datos.Entidades;

/// <summary>
/// Relación entre una persona y la obra donde trabaja (RF-05.02).
/// El estado Programada, Vigente o Cerrada no se guarda: se obtiene de las fechas (ver ReglasObra.Estado).
/// </summary>
public class AsignacionObra : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public string Funcion { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }                     // último día asignado; vacío = sin fecha final
    public DateTime? FechaCierre { get; set; }                  // momento en que se retiró a la persona (RF-05.05)
    public string Motivo { get; set; } = "";                    // motivo del retiro o de la reasignación
}

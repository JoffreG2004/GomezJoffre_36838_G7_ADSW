namespace SCA.Datos.Entidades;

/// <summary>Novedad (RF-07.01) o solicitud de corrección (RF-07.02) que decide el Gerente General (RF-07.03).</summary>
public class Novedad : IEntidad
{
    public string Id { get; set; } = "";
    public string Clase { get; set; } = "Novedad";              // Novedad o Corrección
    public string Tipo { get; set; } = "";                      // valor del catálogo de novedades o de correcciones
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public string IdJornada { get; set; } = "";                 // vacío si ese día no hubo jornada (por ejemplo, Ausencia)
    public DateTime FechaJornada { get; set; }
    public string Justificacion { get; set; } = "";
    public string Estado { get; set; } = "Pendiente";           // Pendiente, Aprobada o Rechazada
    public DateTime FechaRegistro { get; set; }
    public string IdResponsable { get; set; } = "";             // cuenta que la reportó

    // Cambio propuesto (solo en correcciones)
    public string IdMarcacion { get; set; } = "";
    public string TipoMarcacion { get; set; } = "";
    public DateTime? FechaHoraPropuesta { get; set; }
    public string ModalidadPropuesta { get; set; } = "";
    public double? LatitudPropuesta { get; set; }
    public double? LongitudPropuesta { get; set; }

    // Decisión
    public string Observacion { get; set; } = "";
    public DateTime? FechaDecision { get; set; }
    public string IdDecisor { get; set; } = "";
}

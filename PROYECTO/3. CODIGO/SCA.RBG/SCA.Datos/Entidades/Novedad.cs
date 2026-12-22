namespace SCA.Datos.Entidades;

/// <summary>Novedad o solicitud de corrección que decide el Gerente General.</summary>
public class Novedad : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string Tipo { get; set; } = "Novedad";               // Novedad, Corrección o Marcación omitida
    public string Descripcion { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string Estado { get; set; } = "Pendiente";           // Pendiente, Aprobada o Rechazada
    public string IdMarcacion { get; set; } = "";               // Corrección: marcación que se corrige
    public string TipoMarcacion { get; set; } = "";             // Marcación omitida: Entrada, descanso o Salida
    public DateTime FechaHoraPropuesta { get; set; } = DateTime.MinValue;   // hora correcta que se pide
    public string Observacion { get; set; } = "";               // lo que escribe el Gerente al decidir
}

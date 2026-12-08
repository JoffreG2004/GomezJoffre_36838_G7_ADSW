namespace SCA.Datos.Entidades;

/// <summary>Novedad o solicitud de corrección que decide el Gerente General (CU-07).</summary>
public class Novedad : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string Tipo { get; set; } = "Novedad";               // Novedad o Corrección
    public string Descripcion { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Now;
    public string Estado { get; set; } = "Pendiente";           // Pendiente, Aprobada o Rechazada
}

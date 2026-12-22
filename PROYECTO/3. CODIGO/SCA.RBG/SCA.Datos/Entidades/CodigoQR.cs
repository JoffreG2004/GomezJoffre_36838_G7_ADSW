namespace SCA.Datos.Entidades;

/// <summary>Código QR de un Colaborador. Solo uno puede estar activo; los anteriores se conservan (RF-03).</summary>
public class CodigoQR : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string Token { get; set; } = "";                     // RBG-SCA- y 32 caracteres hexadecimales
    public string Estado { get; set; } = "Activo";              // Activo o Inactivo
    public DateTime FechaGeneracion { get; set; }
    public string IdResponsable { get; set; } = "";             // cuenta que lo generó
    public DateTime? FechaDesactivacion { get; set; }
    public string MotivoDesactivacion { get; set; } = "";
    public string IdResponsableDesactivacion { get; set; } = "";
}

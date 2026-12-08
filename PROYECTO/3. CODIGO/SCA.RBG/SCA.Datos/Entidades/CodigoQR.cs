namespace SCA.Datos.Entidades;

/// <summary>Código QR personal de un Colaborador (CU-03). Solo uno puede estar activo.</summary>
public class CodigoQR : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string Token { get; set; } = "";
    public DateTime FechaGeneracion { get; set; } = DateTime.Now;
    public string Estado { get; set; } = "Activo";              // Activo o Inactivo
}

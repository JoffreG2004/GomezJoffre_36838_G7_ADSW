namespace SCA.Datos.Entidades;

/// <summary>Rol configurable: un conjunto de permisos que se asigna a las cuentas (RF-08).</summary>
public class Rol : IEntidad
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Estado { get; set; } = "Activo";              // Activo o Inactivo
    public string Permisos { get; set; } = "";                  // claves Módulo.Acción separadas por coma
    public DateTime FechaCreacion { get; set; }
    public string IdResponsable { get; set; } = "";
    public string MotivoDesactivacion { get; set; } = "";
}

namespace SCA.Datos.Entidades;

/// <summary>Rol configurable que se asigna a las cuentas (CU-08).</summary>
public class Rol : IEntidad
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Estado { get; set; } = "Activo";
}

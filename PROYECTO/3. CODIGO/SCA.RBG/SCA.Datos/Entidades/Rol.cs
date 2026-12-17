namespace SCA.Datos.Entidades;

/// <summary>Rol configurable que se asigna a las cuentas.</summary>
public class Rol : IEntidad
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Estado { get; set; } = "Activo";              // Activo o Inactivo
    public string Motivo { get; set; } = "";                    // por qué se desactivó (se conserva como historial)
}

namespace SCA.Datos.Entidades;

/// <summary>Colaborador o Supervisor registrado por el Gerente General (CU-04).</summary>
public class PersonalObra : IEntidad
{
    public string Id { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string Documento { get; set; } = "";
    public string TipoPersonal { get; set; } = "Colaborador";   // Colaborador o Supervisor
    public string Funcion { get; set; } = "";
    public string Estado { get; set; } = "Activo";              // Activo o Inactivo
}

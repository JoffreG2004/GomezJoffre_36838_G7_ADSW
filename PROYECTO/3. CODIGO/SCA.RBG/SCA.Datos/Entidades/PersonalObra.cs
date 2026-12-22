namespace SCA.Datos.Entidades;

/// <summary>Colaborador o Supervisor registrado una sola vez por el Gerente General (RF-04).</summary>
public class PersonalObra : IEntidad
{
    public string Id { get; set; } = "";                        // PER- + UUIDv4 (40 caracteres), nunca cambia
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string TipoPersonal { get; set; } = "Colaborador";   // Colaborador o Supervisor
    public string TipoDocumento { get; set; } = "";             // Cédula ecuatoriana, Pasaporte o Documento de identidad extranjero
    public string Documento { get; set; } = "";
    public string PaisDocumento { get; set; } = "EC";           // ISO 3166-1 alfa-2
    public string Telefono { get; set; } = "";                  // E.164: + y de 8 a 15 dígitos
    public string Cargo { get; set; } = "";
    public string Estado { get; set; } = "Activo";              // Activo o Inactivo

    public string NombreCompleto => $"{Nombres} {Apellidos}";   // no se guarda: se arma con los dos anteriores
}

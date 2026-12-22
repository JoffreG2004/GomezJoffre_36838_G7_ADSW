namespace SCA.Datos.Entidades;

/// <summary>
/// Cuenta para entrar al sistema, con un único titular y un único rol.
/// Si el titular es personal de obra, sus datos se leen de PersonalObra; si es administrativo, se guardan aquí.
/// </summary>
public class CuentaUsuario : IEntidad
{
    public string Id { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Estado { get; set; } = "";                    // Pendiente de activación, Activa o Inactiva
    public string IdRol { get; set; } = "";                     // vacío hasta que se le asigna un rol (RF-08.02)
    public string IdPersonal { get; set; } = "";                // vacío si el titular es administrativo

    // Datos del titular administrativo
    public string Nombres { get; set; } = "";
    public string Apellidos { get; set; } = "";
    public string TipoDocumento { get; set; } = "";
    public string Documento { get; set; } = "";
    public string PaisDocumento { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string Cargo { get; set; } = "";

    // Seguridad
    public string ClaveHash { get; set; } = "";                 // Argon2id con sal; nunca la contraseña
    public string Token { get; set; } = "";                     // enlace de activación o de recuperación, de un solo uso
    public DateTime? TokenVence { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadaHasta { get; set; }
    public int VersionSesion { get; set; }                      // al aumentar, las sesiones abiertas dejan de servir
}

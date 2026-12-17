namespace SCA.Datos.Entidades;

/// <summary>Cuenta para entrar al sistema. Cada cuenta tiene un único rol.</summary>
public class CuentaUsuario : IEntidad
{
    public string Id { get; set; } = "";
    public string Correo { get; set; } = "";
    public string ClaveHash { get; set; } = "";                 // la contraseña nunca se guarda en texto
    public string Rol { get; set; } = "";
    public string IdPersonal { get; set; } = "";                // vacío si es una cuenta administrativa
    public string Estado { get; set; } = "Activa";              // Pendiente, Activa o Inactiva
    public string Titular { get; set; } = "";                   // nombre del titular de una cuenta administrativa
    public string Token { get; set; } = "";                     // enlace de activación o de recuperación (un solo uso)
    public DateTime TokenVence { get; set; } = DateTime.MinValue;
}

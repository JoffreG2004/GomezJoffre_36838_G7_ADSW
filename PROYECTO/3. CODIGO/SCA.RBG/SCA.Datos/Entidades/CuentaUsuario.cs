namespace SCA.Datos.Entidades;

/// <summary>Cuenta para entrar al sistema (CU-06 y CU-08). Cada cuenta tiene un único rol.</summary>
public class CuentaUsuario : IEntidad
{
    public string Id { get; set; } = "";
    public string Correo { get; set; } = "";
    public string ClaveHash { get; set; } = "";                 // la contraseña nunca se guarda en texto
    public string Rol { get; set; } = "";
    public string IdPersonal { get; set; } = "";                // vacío si es una cuenta administrativa
    public string Estado { get; set; } = "Activa";              // Activa o Inactiva
}

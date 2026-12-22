namespace SCA.Logica;

/// <summary>
/// Quien hace la operación: su cuenta, su titular y los permisos de su único rol Activo.
/// Cada control recibe al actor y revisa el permiso antes de hacer algo (RNF-20: lo que no está concedido se deniega).
/// </summary>
public record Actor(string IdCuenta, string Correo, string IdPersonal, string TipoTitular, string Permisos)
{
    public bool Puede(string permiso) => Permisos.Split(',').Contains(permiso);
}

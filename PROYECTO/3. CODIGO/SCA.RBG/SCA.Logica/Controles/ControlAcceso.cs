using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-06 Acceder al sistema: iniciar sesión y cambiar la contraseña.</summary>
public class ControlAcceso
{
    private readonly Servicio<CuentaUsuario> usuarios;

    public ControlAcceso(Servicio<CuentaUsuario> usuarios) => this.usuarios = usuarios;

    public Resultado<CuentaUsuario> IniciarSesion(string correo, string clave)
    {
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(clave))
            return Resultado<CuentaUsuario>.Error("Ingresa el correo y la contraseña.");

        var cuenta = usuarios.Filtrar(u => u.Correo.Equals(correo.Trim(), StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
        if (cuenta == null || cuenta.ClaveHash != DatosIniciales.Hash(clave))
            return Resultado<CuentaUsuario>.Error("Correo o contraseña incorrectos.");
        if (cuenta.Estado != "Activa")
            return Resultado<CuentaUsuario>.Error("La cuenta está inactiva. Consulta con el Gerente General.");

        return Resultado<CuentaUsuario>.Ok("Bienvenido.", cuenta);
    }

    public Resultado<bool> CambiarContrasena(string idUsuario, string actual, string nueva)
    {
        var cuenta = usuarios.Buscar(idUsuario);
        if (cuenta == null) return Resultado<bool>.Error("No se encontró la cuenta.");
        if (cuenta.ClaveHash != DatosIniciales.Hash(actual)) return Resultado<bool>.Error("La contraseña actual no es correcta.");
        if (nueva.Length < 8 || !nueva.Any(char.IsDigit) || !nueva.Any(char.IsUpper))
            return Resultado<bool>.Error("La nueva contraseña debe tener al menos 8 caracteres, una mayúscula y un número.");

        cuenta.ClaveHash = DatosIniciales.Hash(nueva);
        usuarios.Actualizar(cuenta);
        return Resultado<bool>.Ok("Contraseña actualizada.", true);
    }
}

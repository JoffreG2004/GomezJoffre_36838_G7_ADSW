using System.Security.Cryptography;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Acceso al sistema: iniciar sesión, cambiar la contraseña, activar la cuenta (RF-06.02)
/// y recuperar la contraseña (RF-06.04). Los dos últimos usan un enlace con un token de un solo uso.
/// </summary>
public class ControlAcceso
{
    public const int HorasActivacion = 24;        // el enlace de activación dura 24 horas
    public const int MinutosRecuperacion = 30;    // el enlace de recuperación dura 30 minutos

    private readonly Servicio<CuentaUsuario> usuarios;
    private readonly Servicio<Rol> roles;
    private readonly BuzonCorreo correo;

    public ControlAcceso(Servicio<CuentaUsuario> usuarios, Servicio<Rol> roles, BuzonCorreo correo)
    {
        this.usuarios = usuarios;
        this.roles = roles;
        this.correo = correo;
    }

    public CuentaUsuario? BuscarCuenta(string idUsuario) => usuarios.Buscar(idUsuario);

    public Resultado<CuentaUsuario> IniciarSesion(string correoIngresado, string clave)
    {
        if (string.IsNullOrWhiteSpace(correoIngresado) || string.IsNullOrWhiteSpace(clave))
            return Resultado<CuentaUsuario>.Error("Ingresa el correo y la contraseña.");

        var cuenta = BuscarPorCorreo(correoIngresado);
        if (cuenta != null && cuenta.Estado == "Pendiente")
            return Resultado<CuentaUsuario>.Error("La cuenta todavía no está activada. Usa el enlace que llegó a tu correo.");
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
        if (!ClaveValida(nueva)) return Resultado<bool>.Error(ReglaClave);

        cuenta.ClaveHash = DatosIniciales.Hash(nueva);
        usuarios.Actualizar(cuenta);
        return Resultado<bool>.Ok("Contraseña actualizada.", true);
    }

    /// <summary>true si los correos salen por Gmail; false si solo se guardan como archivo.</summary>
    public bool CorreoReal => correo.EnvioReal;

    // ---------------- RF-06.02 Activar cuenta ----------------

    /// <summary>Crea un token nuevo de 24 horas y envía el enlace de activación al correo de la cuenta.</summary>
    public void EnviarActivacion(CuentaUsuario cuenta, string urlBase)
    {
        cuenta.Token = NuevoToken();
        cuenta.TokenVence = DateTime.Now.AddHours(HorasActivacion);
        usuarios.Actualizar(cuenta);
        correo.Enviar(cuenta.Correo, "Activa tu cuenta de SCA RBG",
            $"Se creó tu cuenta con el rol {cuenta.Rol}.\n" +
            $"Abre este enlace para crear tu contraseña (sirve una sola vez y vence en {HorasActivacion} horas):\n" +
            $"{urlBase}/Acceso/Restablecer?token={cuenta.Token}");
    }

    // ---------------- RF-06.04 Recuperar contraseña ----------------

    /// <summary>
    /// Si el correo es de una cuenta Activa, envía un enlace de 30 minutos.
    /// La respuesta es la misma exista o no la cuenta, para no revelar qué correos están registrados.
    /// </summary>
    public Resultado<bool> SolicitarRecuperacion(string correoIngresado, string urlBase)
    {
        if (string.IsNullOrWhiteSpace(correoIngresado) || !correoIngresado.Contains('@'))
            return Resultado<bool>.Error("Ingresa un correo válido.");

        var cuenta = BuscarPorCorreo(correoIngresado);
        if (cuenta != null && cuenta.Estado == "Activa")
        {
            cuenta.Token = NuevoToken();
            cuenta.TokenVence = DateTime.Now.AddMinutes(MinutosRecuperacion);
            usuarios.Actualizar(cuenta);
            correo.Enviar(cuenta.Correo, "Restablece tu contraseña de SCA RBG",
                "Recibimos un pedido para restablecer tu contraseña.\n" +
                $"Abre este enlace para crear una nueva (sirve una sola vez y vence en {MinutosRecuperacion} minutos):\n" +
                $"{urlBase}/Acceso/Restablecer?token={cuenta.Token}\n" +
                "Si no lo pediste, ignora este correo.");
        }
        string mensaje = CorreoReal
            ? "Si el correo está registrado, te enviamos un enlace para restablecer la contraseña."
            : "Correo no configurado: no se envió ningún correo real. Si la cuenta existe, el enlace quedó guardado en la carpeta CorreosEnviados.";
        return Resultado<bool>.Ok(mensaje, true);
    }

    // ---------------- Usado por los dos enlaces ----------------

    /// <summary>Cuenta dueña del token, solo si el token existe y no venció.</summary>
    public CuentaUsuario? BuscarPorToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        return usuarios.Filtrar(u => u.Token == token && u.TokenVence >= DateTime.Now).FirstOrDefault();
    }

    /// <summary>
    /// Define la contraseña con el enlace. Si la cuenta estaba Pendiente, queda Activa.
    /// El token se borra, así el enlace no se puede volver a usar. Al cambiar la clave,
    /// las sesiones abiertas con la clave anterior se cierran solas (ver Program.cs).
    /// </summary>
    public Resultado<CuentaUsuario> DefinirClave(string token, string nueva, string confirmacion)
    {
        var cuenta = BuscarPorToken(token);
        if (cuenta == null) return Resultado<CuentaUsuario>.Error("El enlace no es válido, ya se usó o venció. Pide uno nuevo.");
        if (nueva != confirmacion) return Resultado<CuentaUsuario>.Error("Las contraseñas no coinciden.");
        if (!ClaveValida(nueva)) return Resultado<CuentaUsuario>.Error(ReglaClave);

        bool activando = cuenta.Estado == "Pendiente";
        if (activando && !roles.Filtrar(r => r.Nombre == cuenta.Rol && r.Estado == "Activo").Any())
            return Resultado<CuentaUsuario>.Error("El rol de la cuenta no está activo. Consulta con el Gerente General.");

        cuenta.ClaveHash = DatosIniciales.Hash(nueva);
        cuenta.Token = "";
        cuenta.TokenVence = DateTime.MinValue;
        if (activando) cuenta.Estado = "Activa";
        usuarios.Actualizar(cuenta);
        return Resultado<CuentaUsuario>.Ok(activando
            ? "Cuenta activada. Ya puedes iniciar sesión con tu nueva contraseña."
            : "Contraseña restablecida. Las sesiones abiertas con la contraseña anterior se cerraron.", cuenta);
    }

    // ---------------- Apoyo ----------------

    private const string ReglaClave = "La nueva contraseña debe tener al menos 8 caracteres, una mayúscula y un número.";

    private static bool ClaveValida(string? clave) =>
        clave != null && clave.Length >= 8 && clave.Any(char.IsDigit) && clave.Any(char.IsUpper);

    private static string NuevoToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(24));   // 48 caracteres al azar

    private CuentaUsuario? BuscarPorCorreo(string correoIngresado) =>
        usuarios.Filtrar(u => u.Correo.Equals(correoIngresado.Trim(), StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
}

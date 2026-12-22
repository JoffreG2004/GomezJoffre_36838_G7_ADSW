namespace SCA.Presentacion.Conexion;

/// <summary>
/// PLANTILLA: esta clase SÍ se sube a GitHub y por eso va vacía. No conecta nada:
/// con ella el sistema arranca en Memoria y los correos se simulan.
///
/// Para conectar tu computadora:
///   1. Copia este archivo en esta misma carpeta con el nombre Credenciales.cs
///   2. Escribe ahí tus datos. Credenciales.cs está en .gitignore: nunca se sube.
/// Cuando existe Credenciales.cs, el proyecto usa esa y deja fuera esta plantilla (ver SCA.Presentacion.csproj).
/// </summary>
public static class Credenciales
{
    // Dónde se guardan los datos: "Memoria", "Excel" o "SqlServer" (vacío = Memoria)
    public static readonly string Repositorio = "";

    // Ejemplo: @"Server=TU_SERVIDOR;Database=SCA_RBG;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=True"
    public static readonly string CadenaSqlServer = "";

    // Cuenta de Gmail que envía los correos de activación y recuperación (vacío = correo simulado)
    public static readonly string CorreoUsuario = "";

    // Contraseña de aplicación de Gmail: 16 letras, no es la clave normal de la cuenta
    public static readonly string CorreoClaveAplicacion = "";
}

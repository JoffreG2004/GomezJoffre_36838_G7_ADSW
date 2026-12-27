using System.Security.Cryptography;
using System.Text.Json;
using SCA.Logica.Servicios;

namespace SCA.Presentacion.Conexion;

/// <summary>Los cuatro datos de conexión de una computadora.</summary>
public record DatosConexion(string Repositorio, string CadenaSqlServer, string CorreoUsuario, string CorreoClaveAplicacion);

/// <summary>
/// Guarda las credenciales cifradas en Conexion/credenciales.cifrado (AES-256). La llave sale de una clave que solo conoce
/// el dueño de la computadora: no se guarda en ningún lado, y sin ella el archivo no se puede leer.
/// </summary>
public class CofreCredenciales
{
    private const int Sal = 16, Nonce = 12, Sello = 16, MinimoClave = 10, Intentos = 3;
    private readonly string archivo, claseReal;

    public CofreCredenciales(string carpeta) => (archivo, claseReal) = (Path.Combine(carpeta, "credenciales.cifrado"), Path.Combine(carpeta, "Credenciales.cs"));

    // ---------------- Cifrar y abrir ----------------

    public void Guardar(DatosConexion datos, string clave)
    {
        byte[] sal = RandomNumberGenerator.GetBytes(Sal), nonce = RandomNumberGenerator.GetBytes(Nonce), sello = new byte[Sello];
        byte[] texto = JsonSerializer.SerializeToUtf8Bytes(datos), cifrado = new byte[texto.Length];
        using var aes = new AesGcm(ClaveSegura.Calcular(clave, sal), Sello);
        aes.Encrypt(nonce, texto, cifrado, sello);
        File.WriteAllBytes(archivo, sal.Concat(nonce).Concat(sello).Concat(cifrado).ToArray());
    }

    /// <summary>Devuelve null si la clave no es la correcta o si alguien cambió el archivo.</summary>
    public DatosConexion? Abrir(string clave)
    {
        byte[] todo = File.ReadAllBytes(archivo);
        if (clave == "" || todo.Length <= Sal + Nonce + Sello) return null;
        byte[] cifrado = todo[(Sal + Nonce + Sello)..], texto = new byte[cifrado.Length];
        using var aes = new AesGcm(ClaveSegura.Calcular(clave, todo[..Sal]), Sello);
        try { aes.Decrypt(todo.AsSpan(Sal, Nonce), cifrado, todo.AsSpan(Sal + Nonce, Sello), texto); }
        catch (CryptographicException) { return null; }
        return JsonSerializer.Deserialize<DatosConexion>(texto);
    }

    // ---------------- Al arrancar el sistema ----------------

    public DatosConexion Obtener()
    {
        var clase = new DatosConexion(Credenciales.Repositorio, Credenciales.CadenaSqlServer, Credenciales.CorreoUsuario, Credenciales.CorreoClaveAplicacion);
        if (!File.Exists(archivo)) return clase;
        for (int i = 0; i < Intentos && !Console.IsInputRedirected; i++)
        {
            string clave = PedirOculto("Clave para abrir las credenciales (Enter = seguir sin ellas): ");
            if (clave == "") break;
            if (Abrir(clave) is { } datos) return datos;
            Console.WriteLine("La clave no es correcta.");
        }
        Console.WriteLine("Las credenciales siguen cerradas: el sistema arranca en Memoria y los correos se simulan.");
        return clase;
    }

    // ---------------- dotnet run -- proteger ----------------

    /// <summary>
    /// Toma los datos escritos en Credenciales.cs o, si no hay, los pide por consola. Los guarda cifrados, comprueba que
    /// se pueden abrir y recién entonces borra Credenciales.cs, para que no quede una copia legible.
    /// </summary>
    public bool Proteger()
    {
        if (Console.IsInputRedirected) return Avisar("Ejecuta esta opción en una ventana de consola.");
        var datos = new DatosConexion(Credenciales.Repositorio, Credenciales.CadenaSqlServer, Credenciales.CorreoUsuario, Credenciales.CorreoClaveAplicacion);
        if (datos is { CadenaSqlServer: "", CorreoUsuario: "", CorreoClaveAplicacion: "" })
        {
            Console.WriteLine("Escribe los datos de conexión. Enter deja un dato vacío.");
            datos = new DatosConexion(Pedir("Dónde guardar (Memoria, Excel o SqlServer): "), Pedir("Cadena de conexión de SQL Server: "),
                Pedir("Cuenta de Gmail que envía los correos: "), PedirOculto("Contraseña de aplicación de Gmail (16 letras, no se ve al escribir): "));
        }
        else Console.WriteLine("Se protegen los datos que están en Credenciales.cs.");

        string clave = PedirOculto($"Inventa la clave que abrirá las credenciales (mínimo {MinimoClave} caracteres, no se ve al escribir): ");
        if (clave.Length < MinimoClave) return Avisar($"La clave necesita al menos {MinimoClave} caracteres. No se cambió nada.");
        if (PedirOculto("Escríbela otra vez: ") != clave) return Avisar("Las dos claves no coinciden. No se cambió nada.");

        Guardar(datos, clave);
        if (Abrir(clave) != datos) return Avisar("No se pudo comprobar el archivo cifrado. Credenciales.cs sigue igual.");
        File.Delete(claseReal);
        Console.WriteLine("Listo: las credenciales quedaron cifradas. Guarda bien la clave, porque no se puede recuperar.");
        return true;
    }

    private static bool Avisar(string mensaje)
    {
        Console.WriteLine(mensaje);
        return false;
    }

    private static string Pedir(string pregunta)
    {
        Console.Write(pregunta);
        return (Console.ReadLine() ?? "").Trim();
    }

    private static string PedirOculto(string pregunta)
    {
        Console.Write(pregunta);
        string escrito = "";
        for (var tecla = Console.ReadKey(true); tecla.Key != ConsoleKey.Enter; tecla = Console.ReadKey(true))
        {
            if (tecla.Key == ConsoleKey.Backspace) escrito = escrito.Length > 0 ? escrito[..^1] : "";
            else if (!char.IsControl(tecla.KeyChar)) escrito += tecla.KeyChar;
        }
        Console.WriteLine();
        return escrito;
    }
}

using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace SCA.Logica.Servicios;

/// <summary>
/// Guarda y comprueba contraseñas con Argon2id (RNF-21): sal aleatoria de 16 bytes por contraseña,
/// 19 MiB de memoria, 2 iteraciones y paralelismo 1. La contraseña no se puede recuperar a partir del resultado.
/// </summary>
public static class ClaveSegura
{
    private const int Memoria = 19 * 1024, Iteraciones = 2, Paralelismo = 1;   // la memoria va en KiB

    public static string Cifrar(string clave)
    {
        byte[] sal = RandomNumberGenerator.GetBytes(16);
        return $"argon2id$m={Memoria},t={Iteraciones},p={Paralelismo}${Convert.ToBase64String(sal)}${Convert.ToBase64String(Calcular(clave, sal))}";
    }

    public static bool Coincide(string clave, string guardada)
    {
        var partes = guardada.Split('$');
        if (clave == "" || partes.Length != 4) return false;
        return CryptographicOperations.FixedTimeEquals(Calcular(clave, Convert.FromBase64String(partes[2])), Convert.FromBase64String(partes[3]));
    }

    /// <summary>Convierte una contraseña y una sal en 32 bytes. También es la llave que cifra las credenciales de conexión.</summary>
    public static byte[] Calcular(string clave, byte[] sal)
    {
        using var argon = new Argon2id(Encoding.UTF8.GetBytes(clave)) { Salt = sal, MemorySize = Memoria, Iterations = Iteraciones, DegreeOfParallelism = Paralelismo };
        return argon.GetBytes(32);
    }

    /// <summary>Token para los enlaces de activación y recuperación: 256 bits al azar en 64 caracteres hexadecimales minúsculos.</summary>
    public static string NuevoToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}

using SCA.Datos.Entidades;

namespace SCA.Logica.Archivos;

/// <summary>Archivo que llega desde la pantalla, antes de revisarlo.</summary>
public record ArchivoSubido(string Nombre, string TipoMime, byte[] Contenido);

/// <summary>Guarda y lee los archivos de evidencia en una carpeta del servidor. En la base solo van sus datos.</summary>
public class ArchivoEvidencias
{
    public const int MaximoBytes = 10 * 1024 * 1024, MaximoArchivos = 3;

    private readonly string carpeta;
    public ArchivoEvidencias(string carpeta)
    {
        this.carpeta = carpeta;
        Directory.CreateDirectory(carpeta);
    }

    private string Ruta(Evidencia e) => Path.Combine(carpeta, e.Id + Path.GetExtension(e.Nombre).ToLowerInvariant());

    public void Guardar(Evidencia e, byte[] contenido) => File.WriteAllBytes(Ruta(e), contenido);

    /// <summary>Contenido del archivo, o null si ya no está o está incompleto.</summary>
    public byte[]? Leer(Evidencia e)
    {
        if (!File.Exists(Ruta(e))) return null;
        var contenido = File.ReadAllBytes(Ruta(e));
        return contenido.Length == e.Bytes ? contenido : null;
    }

    // ---------------- Fotos de los titulares: un JPG por persona, en la misma carpeta (así también entran en el respaldo) ----------------
    public const int MaximoFoto = 2 * 1024 * 1024;
    private string RutaFoto(string idTitular) => Path.Combine(carpeta, $"foto-{idTitular}.jpg");

    public bool TieneFoto(string idTitular) => File.Exists(RutaFoto(idTitular));
    public byte[]? LeerFoto(string idTitular) => TieneFoto(idTitular) ? File.ReadAllBytes(RutaFoto(idTitular)) : null;
    public void GuardarFoto(string idTitular, byte[] contenido) => File.WriteAllBytes(RutaFoto(idTitular), contenido);
    public void QuitarFoto(string idTitular) => File.Delete(RutaFoto(idTitular));

    /// <summary>La pantalla recorta la imagen y la convierte a JPG antes de enviarla; aquí se vuelve a revisar.</summary>
    public static string? RevisarFoto(byte[]? contenido) =>
        contenido is not { Length: > 0 } ? "Foto: elige una imagen."
        : contenido.Length > MaximoFoto ? "Foto: supera el máximo de 2 MB."
        : contenido.Take(3).SequenceEqual(new byte[] { 0xFF, 0xD8, 0xFF }) ? null : "Foto: la imagen no es un JPG válido.";

    /// <summary>Revisa nombre, tamaño y tipo. La extensión, el tipo declarado y el contenido deben coincidir.</summary>
    public static string? Revisar(ArchivoSubido a)
    {
        string nombre = a.Nombre.Trim();
        if (nombre.Length is < 1 or > 120 || nombre.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || nombre.Any(char.IsControl))
            return "Evidencia: el nombre del archivo debe tener entre 1 y 120 caracteres, sin rutas.";
        if (a.Contenido.Length == 0) return $"Evidencia {nombre}: el archivo está vacío.";
        if (a.Contenido.Length > MaximoBytes) return $"Evidencia {nombre}: supera el máximo de 10 MB.";
        string mime = Path.GetExtension(nombre).ToLowerInvariant() switch { ".pdf" => "application/pdf", ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", _ => "" };
        bool contenidoCorrecto = mime switch
        {
            "application/pdf" => Empieza(0x25, 0x50, 0x44, 0x46),
            "image/jpeg" => Empieza(0xFF, 0xD8, 0xFF),
            "image/png" => Empieza(0x89, 0x50, 0x4E, 0x47),
            _ => false
        };
        return contenidoCorrecto && a.TipoMime == mime ? null : $"Evidencia {nombre}: debe ser un archivo PDF, JPG o PNG válido.";

        bool Empieza(params byte[] firma) => a.Contenido.Take(firma.Length).SequenceEqual(firma);
    }
}

using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using SCA.Datos;
using SCA.Datos.Entidades;

namespace SCA.Logica.Servicios;

/// <summary>
/// Respaldo de la información (RNF-12). Guarda en un solo archivo todos los datos y las evidencias, cifrados,
/// junto con su suma de integridad SHA-256. Sirve igual con Memoria, Excel o SQL Server.
/// </summary>
public class Respaldo
{
    public const int DiasConservados = 30;
    private const string Extension = ".respaldo";

    private readonly Almacen datos;
    private readonly string carpetaEvidencias;
    private readonly string carpeta;
    private readonly Func<byte[], byte[]> cifrar, descifrar;

    public Respaldo(Almacen datos, string carpetaEvidencias, string carpeta, Func<byte[], byte[]> cifrar, Func<byte[], byte[]> descifrar)
    {
        this.datos = datos;
        this.carpetaEvidencias = carpetaEvidencias;
        this.carpeta = carpeta;
        this.cifrar = cifrar;
        this.descifrar = descifrar;
        Directory.CreateDirectory(carpeta);
    }

    /// <summary>Hace el respaldo si todavía no hay uno de hoy. Devuelve la ruta del archivo nuevo, o null.</summary>
    public string? CrearSiFalta() =>
        Directory.GetFiles(carpeta, $"SCA_RBG_{Reloj.Hoy:yyyyMMdd}_*{Extension}").Length > 0 ? null : Crear();

    public string Crear()
    {
        using var memoria = new MemoryStream();
        using (var zip = new ZipArchive(memoria, ZipArchiveMode.Create, true))
        {
            lock (datos.Candado)      // nadie cambia los datos mientras se copian
            {
                Recorrer(new Copiador(zip));
                foreach (var archivo in Directory.GetFiles(carpetaEvidencias)) zip.CreateEntryFromFile(archivo, "evidencias/" + Path.GetFileName(archivo));
            }
        }
        string ruta = Path.Combine(carpeta, $"SCA_RBG_{Reloj.Ahora:yyyyMMdd_HHmmss}{Extension}");
        File.WriteAllBytes(ruta, cifrar(memoria.ToArray()));
        File.WriteAllText(ruta + ".sha256", Suma(ruta));
        Abrir(ruta).Dispose();        // comprueba que el archivo recién creado se puede leer

        foreach (var viejo in Directory.GetFiles(carpeta, "SCA_RBG_*" + Extension).Where(a => File.GetLastWriteTime(a) < DateTime.Now.AddDays(-DiasConservados - 1)))
        {
            File.Delete(viejo);
            File.Delete(viejo + ".sha256");
        }
        return ruta;
    }

    /// <summary>Restaura un respaldo en un repositorio vacío. No mezcla ni borra datos existentes.</summary>
    public string Restaurar(string ruta)
    {
        if (datos.Usuarios.Listar().Count > 0 || datos.Personal.Listar().Count > 0)
            return "No se restauró: el repositorio ya tiene datos. Usa una base de datos vacía o mueve el archivo de Excel actual a otra carpeta.";
        if (!File.Exists(ruta) || !File.Exists(ruta + ".sha256")) return "No se restauró: falta el archivo de respaldo o su suma de integridad (.sha256).";
        if (File.ReadAllText(ruta + ".sha256").Trim() != Suma(ruta)) return "No se restauró: el archivo está dañado, su suma de integridad no coincide.";
        using var zip = Abrir(ruta);
        Recorrer(new Restaurador(zip));
        foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("evidencias/") && e.Name != ""))
            e.ExtractToFile(Path.Combine(carpetaEvidencias, e.Name), true);
        return $"Respaldo restaurado: {datos.Personal.Listar().Count} personas, {datos.Jornadas.Listar().Count} jornadas y {datos.Marcaciones.Listar().Count} marcaciones.";
    }

    private ZipArchive Abrir(string ruta) => new(new MemoryStream(descifrar(File.ReadAllBytes(ruta))), ZipArchiveMode.Read);
    private static string Suma(string ruta) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(ruta))).ToLowerInvariant();

    // El orden respeta las relaciones entre las tablas de SQL Server
    private void Recorrer(IPaso paso)
    {
        paso.Hacer(datos.Personal); paso.Hacer(datos.Roles); paso.Hacer(datos.Usuarios); paso.Hacer(datos.Obras); paso.Hacer(datos.Configuraciones);
        paso.Hacer(datos.Horarios); paso.Hacer(datos.Asignaciones); paso.Hacer(datos.CodigosQR); paso.Hacer(datos.Jornadas); paso.Hacer(datos.Novedades);
        paso.Hacer(datos.Marcaciones); paso.Hacer(datos.Evidencias); paso.Hacer(datos.Bitacora);
    }

    private interface IPaso { void Hacer<T>(Servicio<T> servicio) where T : IEntidad; }

    private class Copiador : IPaso
    {
        private readonly ZipArchive zip;
        public Copiador(ZipArchive zip) => this.zip = zip;
        public void Hacer<T>(Servicio<T> servicio) where T : IEntidad
        {
            using var destino = zip.CreateEntry(typeof(T).Name + ".json").Open();
            JsonSerializer.Serialize(destino, servicio.Listar());
        }
    }

    private class Restaurador : IPaso
    {
        private readonly ZipArchive zip;
        public Restaurador(ZipArchive zip) => this.zip = zip;
        public void Hacer<T>(Servicio<T> servicio) where T : IEntidad
        {
            using var origen = zip.GetEntry(typeof(T).Name + ".json")!.Open();
            var lista = JsonSerializer.Deserialize<List<T>>(origen)!;
            // Un ajuste apunta a su marcación original: las originales se guardan primero
            if (lista is List<MarcacionAsistencia> marcas) lista = marcas.OrderBy(m => m.Estado == "Ajustada").Cast<T>().ToList();
            servicio.GuardarJuntos(new(), lista);
        }
    }
}

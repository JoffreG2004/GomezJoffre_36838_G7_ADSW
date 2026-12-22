using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;

namespace SCA.Datos;

/// <summary>
/// BRIDGE - arma el puente: decide en qué repositorio se guardan los datos.
/// Es el único lugar que cambia al pasar de Memoria a Excel o a SQL Server.
/// No contiene claves ni servidores: esos valores llegan de la clase Credenciales, que no se sube a GitHub.
/// </summary>
public class ConexionDatos
{
    private readonly string rutaExcel;
    private readonly string cadenaSql;

    /// <summary>Repositorio elegido: "Memoria", "Excel" o "SqlServer".</summary>
    public string Tipo { get; }

    /// <param name="tipo">"Memoria", "Excel" o "SqlServer".</param>
    /// <param name="rutaExcel">Archivo que usa RepositorioExcel.</param>
    /// <param name="cadenaSql">Servidor y base que usa RepositorioSqlServer.</param>
    /// <param name="rutaScript">Script que crea las tablas la primera vez.</param>
    public ConexionDatos(string? tipo, string rutaExcel, string? cadenaSql, string rutaScript)
    {
        Tipo = string.IsNullOrEmpty(tipo) ? "Memoria" : tipo;
        this.rutaExcel = rutaExcel;
        this.cadenaSql = cadenaSql ?? "";

        if (Tipo == "SqlServer")
        {
            if (this.cadenaSql == "")
                throw new InvalidOperationException("Falta la conexión a SQL Server: escribe CadenaSqlServer en SCA.Presentacion/Conexion/Credenciales.cs.");
            BaseDatosSql.Preparar(this.cadenaSql, rutaScript);     // crea la base y sus tablas la primera vez
        }
    }

    /// <summary>Crea el repositorio elegido para un tipo de dato.</summary>
    public IRepositorio<T> Crear<T>() where T : IEntidad, new() => Tipo switch
    {
        "Excel" => new RepositorioExcel<T>(rutaExcel),
        "SqlServer" => new RepositorioSqlServer<T>(cadenaSql),
        _ => new RepositorioMemoria<T>()
    };
}

using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SCA.Datos;

/// <summary>
/// Deja lista la base de datos SQL Server antes de usar RepositorioSqlServer:
/// crea la base si no existe y ejecuta el script con las tablas si todavía no están.
/// Así basta con ejecutar la aplicación: no hay que crear nada a mano.
/// </summary>
public static class BaseDatosSql
{
    private static readonly string[] tablas =
    {
        "EventoBitacora", "Evidencia", "Novedad", "MarcacionAsistencia", "Jornada", "CodigoQR", "AsignacionObra",
        "HorarioObra", "ConfiguracionObra", "Obra", "CuentaUsuario", "Rol", "PersonalObra"
    };

    public static void Preparar(string cadenaConexion, string rutaScript)
    {
        string nombreBase = new SqlConnectionStringBuilder(cadenaConexion).InitialCatalog;

        // 1. Crear la base de datos (conectándose a "master", que siempre existe)
        var maestro = new SqlConnectionStringBuilder(cadenaConexion) { InitialCatalog = "master" };
        using (var conexion = new SqlConnection(maestro.ConnectionString))
        {
            conexion.Open();
            Ejecutar(conexion, $"IF DB_ID('{nombreBase}') IS NULL CREATE DATABASE [{nombreBase}]");
        }

        // 2. Crear las tablas si todavía no están
        using var bd = new SqlConnection(cadenaConexion);
        bd.Open();
        if (ExisteTabla(bd, "EventoBitacora")) return;

        // Si la base es de una versión anterior, sus tablas se guardan en otro esquema (no se borra nada)
        if (ExisteTabla(bd, "PersonalObra"))
        {
            string respaldo = $"anterior_{DateTime.Now:yyyyMMdd_HHmmss}";
            Ejecutar(bd, $"CREATE SCHEMA [{respaldo}]");
            foreach (var tabla in tablas)
                Ejecutar(bd, $"IF OBJECT_ID('dbo.{tabla}') IS NOT NULL ALTER SCHEMA [{respaldo}] TRANSFER dbo.[{tabla}]");
        }

        // El script separa sus bloques con GO, como en SQL Server Management Studio
        string script = File.ReadAllText(rutaScript);
        foreach (var bloque in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(bloque)) Ejecutar(bd, bloque);
    }

    private static bool ExisteTabla(SqlConnection conexion, string tabla)
    {
        using var comando = new SqlCommand($"SELECT OBJECT_ID('dbo.{tabla}')", conexion);
        return comando.ExecuteScalar() != DBNull.Value;
    }

    private static void Ejecutar(SqlConnection conexion, string sql)
    {
        using var comando = new SqlCommand(sql, conexion);
        comando.ExecuteNonQuery();
    }
}

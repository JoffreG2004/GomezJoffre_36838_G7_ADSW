using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace SCA.Datos;

/// <summary>
/// Deja lista la base de datos SQL Server antes de usar RepositorioSqlServer.
/// Si la base no existe, la crea; si no tiene tablas (o son de una versión anterior), ejecuta el script con las tablas y los datos de prueba.
/// Así basta con ejecutar la aplicación: no hay que crear nada a mano.
/// </summary>
public static class BaseDatosSql
{
    public static void Preparar(string cadenaConexion, string rutaScript)
    {
        var datos = new SqlConnectionStringBuilder(cadenaConexion);
        string nombreBase = datos.InitialCatalog;

        // 1. Crear la base de datos (conectándose a "master", que siempre existe)
        var maestro = new SqlConnectionStringBuilder(cadenaConexion) { InitialCatalog = "master" };
        using (var conexion = new SqlConnection(maestro.ConnectionString))
        {
            conexion.Open();
            Ejecutar(conexion, $"IF DB_ID('{nombreBase}') IS NULL CREATE DATABASE [{nombreBase}]");
        }

        // 2. Crear las tablas y cargar los datos de prueba si todavía no están
        using var bd = new SqlConnection(cadenaConexion);
        bd.Open();
        using var revisar = new SqlCommand("SELECT OBJECT_ID('PersonalObra')", bd);
        if (revisar.ExecuteScalar() != DBNull.Value)
        {
            // Si la base es de una versión anterior (sin las columnas de permisos por rol),
            // sus tablas se guardan en otro esquema (no se borra nada) y se crean las actuales con el script.
            using var version = new SqlCommand("SELECT COL_LENGTH('Rol', 'Pantallas')", bd);
            if (version.ExecuteScalar() != DBNull.Value) return;
            string respaldo = $"anterior_{DateTime.Now:yyyyMMdd_HHmmss}";
            Ejecutar(bd, $"CREATE SCHEMA [{respaldo}]");
            foreach (var tabla in new[] { "CuentaUsuario", "Rol", "Novedad", "MarcacionAsistencia", "CodigoQR", "AsignacionObra", "Obra", "PersonalObra" })
                Ejecutar(bd, $"IF OBJECT_ID('dbo.{tabla}') IS NOT NULL ALTER SCHEMA [{respaldo}] TRANSFER dbo.[{tabla}]");
        }

        // El script separa sus bloques con GO, como en SQL Server Management Studio
        string script = File.ReadAllText(rutaScript);
        foreach (var bloque in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            if (!string.IsNullOrWhiteSpace(bloque)) Ejecutar(bd, bloque);
    }

    private static void Ejecutar(SqlConnection conexion, string sql)
    {
        using var comando = new SqlCommand(sql, conexion);
        comando.ExecuteNonQuery();
    }
}

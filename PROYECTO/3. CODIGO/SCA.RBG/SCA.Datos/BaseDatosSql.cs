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
            // Si la base es de una versión anterior (sin las columnas de activación de cuentas),
            // se borran sus tablas para volver a crearlas con el script actual.
            using var version = new SqlCommand("SELECT COL_LENGTH('CuentaUsuario', 'Token')", bd);
            if (version.ExecuteScalar() != DBNull.Value) return;
            Ejecutar(bd, "DROP TABLE IF EXISTS CuentaUsuario, Rol, Novedad, MarcacionAsistencia, CodigoQR, AsignacionObra, Obra, PersonalObra");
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

using System.Reflection;
using Microsoft.Data.SqlClient;
using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Concrete Implementor 3.
/// Guarda los datos en una base de datos SQL Server. Cada entidad tiene su propia tabla
/// (por ejemplo PersonalObra) y cada propiedad es una columna. Id es la clave primaria.
/// La lógica no sabe que existe esta clase: solo conoce IRepositorio&lt;T&gt;.
/// </summary>
public class RepositorioSqlServer<T> : IRepositorio<T> where T : IEntidad, new()
{
    private readonly string cadenaConexion;
    private readonly string tabla = typeof(T).Name;                     // ejemplo: tabla "PersonalObra"
    private readonly PropertyInfo[] columnas = typeof(T).GetProperties();

    public RepositorioSqlServer(string cadenaConexion)
    {
        this.cadenaConexion = cadenaConexion;
    }

    public string Origen => "SQL Server (" + new SqlConnectionStringBuilder(cadenaConexion).InitialCatalog + ")";

    public void Agregar(T entidad)
    {
        string nombres = string.Join(", ", columnas.Select(c => c.Name));
        string parametros = string.Join(", ", columnas.Select(c => "@" + c.Name));
        Ejecutar($"INSERT INTO {tabla} ({nombres}) VALUES ({parametros})", entidad);
    }

    public void Actualizar(T entidad)
    {
        string cambios = string.Join(", ", columnas.Where(c => c.Name != "Id").Select(c => $"{c.Name} = @{c.Name}"));
        Ejecutar($"UPDATE {tabla} SET {cambios} WHERE Id = @Id", entidad);
    }

    public List<T> Listar() => Consultar($"SELECT * FROM {tabla} ORDER BY Id", null);

    public T? BuscarPorId(string id) => Consultar($"SELECT * FROM {tabla} WHERE Id = @Id", id).FirstOrDefault();

    // ---------------- Apoyo ----------------

    // INSERT y UPDATE: cada propiedad de la entidad se envía como parámetro (evita inyección SQL).
    private void Ejecutar(string sql, T entidad)
    {
        using var conexion = new SqlConnection(cadenaConexion);
        conexion.Open();
        using var comando = new SqlCommand(sql, conexion);
        foreach (var c in columnas)
        {
            var parametro = comando.Parameters.AddWithValue("@" + c.Name, c.GetValue(entidad) ?? DBNull.Value);
            if (c.PropertyType == typeof(DateTime)) parametro.SqlDbType = System.Data.SqlDbType.DateTime2;   // acepta fechas vacías (01/01/0001)
        }
        comando.ExecuteNonQuery();
    }

    // SELECT: cada fila del resultado se pasa a un objeto de la entidad.
    private List<T> Consultar(string sql, string? id)
    {
        var resultado = new List<T>();
        using var conexion = new SqlConnection(cadenaConexion);
        conexion.Open();
        using var comando = new SqlCommand(sql, conexion);
        if (id != null) comando.Parameters.AddWithValue("@Id", id);
        using var lector = comando.ExecuteReader();
        while (lector.Read())
        {
            var entidad = new T();
            foreach (var c in columnas)
            {
                object valor = lector[c.Name];
                c.SetValue(entidad, valor == DBNull.Value ? null : valor);
            }
            resultado.Add(entidad);
        }
        return resultado;
    }
}

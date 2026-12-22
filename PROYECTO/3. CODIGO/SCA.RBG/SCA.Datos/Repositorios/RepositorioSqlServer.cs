using System.Data;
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
    private readonly PropertyInfo[] columnas = Columnas.De<T>();

    public RepositorioSqlServer(string cadenaConexion)
    {
        this.cadenaConexion = cadenaConexion;
    }

    public string Origen => "SQL Server (" + new SqlConnectionStringBuilder(cadenaConexion).InitialCatalog + ")";

    public List<T> Listar() => Consultar($"SELECT * FROM {tabla}", null);
    public T? BuscarPorId(string id) => Consultar($"SELECT * FROM {tabla} WHERE Id = @Id", id).FirstOrDefault();

    public void Agregar(T entidad) => GuardarJuntos(new(), new() { entidad });
    public void Actualizar(T entidad) => GuardarJuntos(new() { entidad }, new());

    /// <summary>Todos los cambios van en una transacción: si uno falla, no se guarda ninguno.</summary>
    public void GuardarJuntos(List<T> actualizados, List<T> nuevos)
    {
        string cambios = string.Join(", ", columnas.Where(c => c.Name != "Id").Select(c => $"[{c.Name}] = @{c.Name}"));
        string nombres = string.Join(", ", columnas.Select(c => $"[{c.Name}]"));
        string parametros = string.Join(", ", columnas.Select(c => "@" + c.Name));

        using var conexion = new SqlConnection(cadenaConexion);
        conexion.Open();
        using var transaccion = conexion.BeginTransaction();
        foreach (var entidad in actualizados)
            Ejecutar(conexion, transaccion, $"UPDATE {tabla} SET {cambios} WHERE Id = @Id", entidad);
        foreach (var entidad in nuevos)
            Ejecutar(conexion, transaccion, $"INSERT INTO {tabla} ({nombres}) VALUES ({parametros})", entidad);
        transaccion.Commit();
    }

    // ---------------- Apoyo ----------------

    // INSERT y UPDATE: cada propiedad de la entidad se envía como parámetro (evita inyección SQL).
    private void Ejecutar(SqlConnection conexion, SqlTransaction transaccion, string sql, T entidad)
    {
        using var comando = new SqlCommand(sql, conexion, transaccion);
        foreach (var c in columnas)
        {
            object? valor = c.GetValue(entidad);
            if (valor is "") valor = null;                               // un texto vacío se guarda como NULL (sin valor)
            var parametro = comando.Parameters.AddWithValue("@" + c.Name, valor ?? DBNull.Value);
            if (valor is DateTime) parametro.SqlDbType = SqlDbType.DateTime2;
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
                if (valor == DBNull.Value) c.SetValue(entidad, c.PropertyType == typeof(string) ? "" : null);
                else c.SetValue(entidad, valor);
            }
            resultado.Add(entidad);
        }
        return resultado;
    }
}

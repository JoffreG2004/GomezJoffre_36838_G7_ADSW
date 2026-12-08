using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Concrete Implementor 1.
/// Guarda los datos en una lista en memoria. List&lt;T&gt; es el equivalente en C# del ArrayList de Java.
/// Los datos se pierden al cerrar la aplicación.
/// </summary>
public class RepositorioMemoria<T> : IRepositorio<T> where T : IEntidad
{
    private readonly List<T> datos;

    public RepositorioMemoria(IEnumerable<T> datosIniciales)
    {
        datos = new List<T>(datosIniciales);
    }

    public string Origen => "ArrayList en memoria";

    public void Agregar(T entidad) => datos.Add(entidad);

    public List<T> Listar() => new List<T>(datos);   // copia, para que nadie cambie la lista desde afuera

    public T? BuscarPorId(string id) => datos.FirstOrDefault(d => d.Id == id);

    public void Actualizar(T entidad)
    {
        int posicion = datos.FindIndex(d => d.Id == entidad.Id);
        if (posicion >= 0) datos[posicion] = entidad;
    }
}

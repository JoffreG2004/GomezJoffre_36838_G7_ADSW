using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Concrete Implementor 1.
/// Guarda los datos en una lista en memoria. Se pierden al cerrar la aplicación.
/// </summary>
public class RepositorioMemoria<T> : IRepositorio<T> where T : IEntidad, new()
{
    private readonly List<T> datos = new();
    private readonly object candado = new();     // un solo cambio a la vez

    public string Origen => "Memoria";

    public List<T> Listar()
    {
        lock (candado) return datos.Select(Columnas.Copiar).ToList();
    }

    public T? BuscarPorId(string id)
    {
        lock (candado)
        {
            var encontrado = datos.FirstOrDefault(d => d.Id == id);
            return encontrado == null ? default : Columnas.Copiar(encontrado);
        }
    }

    public void Agregar(T entidad) => GuardarJuntos(new(), new() { entidad });
    public void Actualizar(T entidad) => GuardarJuntos(new() { entidad }, new());

    public void GuardarJuntos(List<T> actualizados, List<T> nuevos)
    {
        lock (candado)
        {
            foreach (var entidad in actualizados)
            {
                int posicion = datos.FindIndex(d => d.Id == entidad.Id);
                if (posicion >= 0) datos[posicion] = Columnas.Copiar(entidad);
            }
            datos.AddRange(nuevos.Select(Columnas.Copiar));
        }
    }
}

using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;

namespace SCA.Logica.Servicios;

/// <summary>
/// BRIDGE - Abstraction. Operaciones de la lógica sobre los datos: agregar, listar, buscar y actualizar.
/// No depende de dónde se guardan: eso lo resuelve el repositorio.
/// </summary>
public abstract class Servicio<T> where T : IEntidad
{
    protected readonly IRepositorio<T> repositorio;

    protected Servicio(IRepositorio<T> repositorio)
    {
        this.repositorio = repositorio;
    }

    public abstract bool Agregar(T entidad);
    public abstract bool Actualizar(T entidad);
    public abstract bool GuardarJuntos(List<T> actualizados, List<T> nuevos);

    public List<T> Listar() => repositorio.Listar();
    public T? Buscar(string? id) => string.IsNullOrEmpty(id) ? default : repositorio.BuscarPorId(id);
    public List<T> Filtrar(Func<T, bool> condicion) => repositorio.Listar().Where(condicion).ToList();
    public string Origen => repositorio.Origen;

    /// <summary>Identificador nuevo: un UUIDv4 de 36 caracteres.</summary>
    public static string NuevoId() => Guid.NewGuid().ToString();
}

using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;

namespace SCA.Logica.Servicios;

/// <summary>
/// Operaciones de la lógica sobre los datos: agregar, listar, buscar y actualizar.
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

    public List<T> Listar() => repositorio.Listar();
    public T? Buscar(string id) => repositorio.BuscarPorId(id);
    public List<T> Filtrar(Func<T, bool> condicion) => repositorio.Listar().Where(condicion).ToList();
    public string Origen => repositorio.Origen;

    /// <summary>Genera el siguiente código, por ejemplo PER-004.</summary>
    public string SiguienteId(string prefijo) => $"{prefijo}-{repositorio.Listar().Count + 1:000}";
}

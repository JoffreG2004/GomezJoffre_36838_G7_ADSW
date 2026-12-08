using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;

namespace SCA.Logica.Servicios;

/// <summary>
/// BRIDGE - Abstraction.
/// Define QUÉ puede hacer la lógica con los datos (agregar, listar, buscar, actualizar).
/// El atributo "repositorio" es el PUENTE: es de tipo interfaz, así que el servicio
/// no sabe si los datos están en un ArrayList o en un Excel.
/// </summary>
public abstract class Servicio<T> where T : IEntidad
{
    protected readonly IRepositorio<T> repositorio;   // <- EL PUENTE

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

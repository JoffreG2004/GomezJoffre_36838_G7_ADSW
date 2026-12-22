using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Implementor. Operaciones para guardar y leer datos.
/// No hay "Eliminar": los registros se inactivan, no se borran.
/// </summary>
public interface IRepositorio<T> where T : IEntidad
{
    void Agregar(T entidad);
    List<T> Listar();
    T? BuscarPorId(string id);
    void Actualizar(T entidad);

    /// <summary>Actualiza unos registros y agrega otros en una sola operación: se guardan todos o ninguno.</summary>
    void GuardarJuntos(List<T> actualizados, List<T> nuevos);

    string Origen { get; }      // de dónde salen los datos
}

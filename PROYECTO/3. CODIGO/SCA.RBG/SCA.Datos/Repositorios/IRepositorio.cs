using SCA.Datos.Entidades;

namespace SCA.Datos.Repositorios;

/// <summary>
/// BRIDGE - Implementor.
/// Dice QUÉ operaciones de guardado existen, pero no CÓMO se hacen.
/// No hay "Eliminar" porque el SRS pide inactivar y no borrar registros.
/// </summary>
public interface IRepositorio<T> where T : IEntidad
{
    void Agregar(T entidad);
    List<T> Listar();
    T? BuscarPorId(string id);
    void Actualizar(T entidad);
    string Origen { get; }      // texto que se muestra en pantalla: de dónde salen los datos
}

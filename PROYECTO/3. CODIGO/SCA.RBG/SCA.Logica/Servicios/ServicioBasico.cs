using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;

namespace SCA.Logica.Servicios;

/// <summary>
/// BRIDGE - Refined Abstraction.
/// Revisa las reglas comunes a todos los datos antes de cruzar el puente:
/// que exista el Id, que no se repita al agregar y que exista al actualizar.
/// </summary>
public class ServicioBasico<T> : Servicio<T> where T : IEntidad
{
    public ServicioBasico(IRepositorio<T> repositorio) : base(repositorio) { }

    public override bool Agregar(T entidad)
    {
        if (entidad == null || string.IsNullOrWhiteSpace(entidad.Id)) return false;
        if (repositorio.BuscarPorId(entidad.Id) != null) return false;   // Id repetido
        repositorio.Agregar(entidad);                                     // cruza el puente
        return true;
    }

    public override bool Actualizar(T entidad)
    {
        if (entidad == null || repositorio.BuscarPorId(entidad.Id) == null) return false;
        repositorio.Actualizar(entidad);                                  // cruza el puente
        return true;
    }
}

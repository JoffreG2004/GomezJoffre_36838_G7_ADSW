using SCA.Datos.Entidades;
using SCA.Datos.Repositorios;

namespace SCA.Logica.Servicios;

/// <summary>
/// BRIDGE - Refined Abstraction. Revisa las reglas comunes a todos los datos antes de guardarlos:
/// que exista el Id, que no se repita al agregar y que exista al actualizar.
/// </summary>
public class ServicioBasico<T> : Servicio<T> where T : IEntidad
{
    public ServicioBasico(IRepositorio<T> repositorio) : base(repositorio) { }

    public override bool Agregar(T entidad) => GuardarJuntos(new(), new() { entidad });
    public override bool Actualizar(T entidad) => GuardarJuntos(new() { entidad }, new());

    public override bool GuardarJuntos(List<T> actualizados, List<T> nuevos)
    {
        if (nuevos.Any(n => string.IsNullOrWhiteSpace(n.Id) || repositorio.BuscarPorId(n.Id) != null)) return false;   // sin Id o repetido
        if (actualizados.Any(a => repositorio.BuscarPorId(a.Id) == null)) return false;                                 // no existe
        repositorio.GuardarJuntos(actualizados, nuevos);
        return true;
    }
}

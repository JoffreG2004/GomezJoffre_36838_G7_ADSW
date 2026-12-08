namespace SCA.Datos.Entidades;

/// <summary>
/// Toda entidad del sistema tiene un identificador de texto.
/// Lo usan los repositorios para buscar y actualizar.
/// </summary>
public interface IEntidad
{
    string Id { get; set; }
}

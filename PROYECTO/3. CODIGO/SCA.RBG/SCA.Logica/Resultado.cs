namespace SCA.Logica;

/// <summary>Un dato que cambia: su nombre, el valor actual y el nuevo. Se muestra antes de confirmar y se guarda en la bitácora.</summary>
public record Cambio(string Campo, string Anterior, string Nuevo);

/// <summary>
/// Respuesta de cada operación: si salió bien, el mensaje para la pantalla y el dato obtenido.
/// Si PideConfirmacion es true, todavía no se guardó nada: la pantalla muestra los cambios y espera la confirmación.
/// </summary>
public class Resultado<T>
{
    public bool Exito { get; init; }
    public string Mensaje { get; init; } = "";
    public T? Dato { get; init; }
    public bool PideConfirmacion { get; init; }
    public List<Cambio> Cambios { get; init; } = new();

    public static Resultado<T> Ok(string mensaje, T? dato = default) => new() { Exito = true, Mensaje = mensaje, Dato = dato };
    public static Resultado<T> Error(string mensaje) => new() { Exito = false, Mensaje = mensaje };
    public static Resultado<T> Error(IEnumerable<string> errores) => new() { Exito = false, Mensaje = string.Join(" ", errores) };
    public static Resultado<T> Confirmar(string mensaje, List<Cambio> cambios) => new() { PideConfirmacion = true, Mensaje = mensaje, Cambios = cambios };
}

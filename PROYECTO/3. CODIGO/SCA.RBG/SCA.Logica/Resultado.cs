namespace SCA.Logica;

/// <summary>Respuesta de cada operación: si salió bien, el mensaje para la pantalla y el dato obtenido.</summary>
public class Resultado<T>
{
    public bool Exito { get; init; }
    public string Mensaje { get; init; } = "";
    public T? Dato { get; init; }

    public static Resultado<T> Ok(string mensaje, T? dato = default) => new() { Exito = true, Mensaje = mensaje, Dato = dato };
    public static Resultado<T> Error(string mensaje) => new() { Exito = false, Mensaje = mensaje };
}

using SCA.Datos.Entidades;

namespace SCA.Logica.Observador;

/// <summary>
/// OBSERVER - dato que el sujeto envía a los observadores.
/// Resume cómo terminó un intento de check-in: "Registrado" o "No registrado".
/// </summary>
public record EventoCheckIn(
    int Numero,
    string? IdPersonal,
    string Estado,
    string Mensaje,
    MarcacionAsistencia? Marcacion,
    DateTime FechaHora)
{
    public const string Registrado = "Registrado";
    public const string NoRegistrado = "No registrado";
}

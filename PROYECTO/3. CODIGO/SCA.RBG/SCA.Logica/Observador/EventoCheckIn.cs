namespace SCA.Logica.Observador;

/// <summary>
/// Resume cómo terminó un intento de check-in: "Registrado" o "No registrado".
/// </summary>
public record EventoCheckIn(
    int Numero,
    string IdPersonal,          // vacío si no se pudo identificar a la persona
    string IdObra,
    string Estado,
    string Mensaje,
    string Tipo,                // Entrada, Salida al descanso... (vacío si no se registró)
    string Modalidad,
    DateTime FechaHora)
{
    public const string Registrado = "Registrado";
    public const string NoRegistrado = "No registrado";
}

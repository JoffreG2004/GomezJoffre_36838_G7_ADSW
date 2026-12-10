namespace SCA.Logica.Observador;

/// <summary>
/// OBSERVER - Concrete Observer.
/// Cuenta cuántos check-in del día quedaron registrados y cuántos no, para el resumen de la obra.
/// </summary>
public class ResumenCheckIn : IObservadorCheckIn
{
    private DateTime dia = DateTime.Today;
    private readonly object candado = new();

    public int Registrados { get; private set; }
    public int NoRegistrados { get; private set; }

    public void Actualizar(EventoCheckIn evento)
    {
        lock (candado)
        {
            if (evento.FechaHora.Date != dia)   // cambia el día: el conteo empieza de nuevo
            {
                dia = evento.FechaHora.Date;
                Registrados = 0;
                NoRegistrados = 0;
            }
            if (evento.Estado == EventoCheckIn.Registrado) Registrados++;
            else NoRegistrados++;
        }
    }
}

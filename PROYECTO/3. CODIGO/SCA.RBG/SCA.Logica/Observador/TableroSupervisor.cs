namespace SCA.Logica.Observador;

/// <summary>
/// OBSERVER - Concrete Observer.
/// Guarda los últimos check-in, registrados y no registrados, para mostrarlos en la pantalla
/// de la obra. La pantalla se recarga cuando cambia el número del último check-in.
/// </summary>
public class TableroSupervisor : IObservadorCheckIn
{
    private const int Maximo = 8;
    private readonly List<EventoCheckIn> ultimos = new();
    private readonly object candado = new();

    public void Actualizar(EventoCheckIn evento)
    {
        lock (candado)
        {
            ultimos.Insert(0, evento);
            if (ultimos.Count > Maximo) ultimos.RemoveAt(ultimos.Count - 1);
        }
    }

    public List<EventoCheckIn> Ultimos()
    {
        lock (candado) return ultimos.ToList();
    }

    /// <summary>Número del último check-in recibido; 0 si todavía no hay ninguno.</summary>
    public int UltimoNumero()
    {
        lock (candado) return ultimos.Count == 0 ? 0 : ultimos[0].Numero;
    }
}

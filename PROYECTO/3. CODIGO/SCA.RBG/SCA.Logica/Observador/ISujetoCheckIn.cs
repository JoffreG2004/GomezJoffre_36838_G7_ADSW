namespace SCA.Logica.Observador;

/// <summary>Guarda la lista de observadores y les avisa cada cambio de estado del check-in.</summary>
public interface ISujetoCheckIn
{
    void Suscribir(IObservadorCheckIn observador);
    void Desuscribir(IObservadorCheckIn observador);
    void Notificar(EventoCheckIn evento);
}

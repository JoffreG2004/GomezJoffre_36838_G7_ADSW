namespace SCA.Logica.Observador;

/// <summary>Toda clase que quiera enterarse del resultado de un check-in.</summary>
public interface IObservadorCheckIn
{
    void Actualizar(EventoCheckIn evento);
}

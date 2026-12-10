namespace SCA.Logica.Observador;

/// <summary>OBSERVER - Observer: toda clase que quiera enterarse del resultado de un check-in.</summary>
public interface IObservadorCheckIn
{
    void Actualizar(EventoCheckIn evento);
}

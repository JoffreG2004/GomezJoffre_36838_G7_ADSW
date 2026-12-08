package U2T3.mediador;

/**
 * Patron Mediator: Colleague.
 * Cada panel de la pantalla conoce solo al mediador.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface Componente {
    void setMediador(Mediador mediador);
}

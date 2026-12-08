package U2T3.mediador;

/**
 * Patron Mediator: Mediator.
 * Los componentes de la pantalla no se hablan entre ellos, solo le avisan al mediador.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface Mediador {
    void notificar(Componente emisor, String evento);
}

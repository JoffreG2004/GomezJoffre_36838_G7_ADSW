package U2T3.observador;

/**
 * Patron Observer: Subject.
 * Lleva la lista de observadores y les avisa cada vez que pasa algo.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface SujetoProceso {
    void agregarObservador(ObservadorProceso observador);
    void quitarObservador(ObservadorProceso observador);
    void notificarObservadores(String tipo, String mensaje);
}

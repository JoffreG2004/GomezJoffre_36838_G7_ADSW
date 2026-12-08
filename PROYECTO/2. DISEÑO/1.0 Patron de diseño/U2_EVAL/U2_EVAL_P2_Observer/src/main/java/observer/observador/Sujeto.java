package observer.observador;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public interface Sujeto {
    void agregarObservador(Observador observador);
    void quitarObservador(Observador observador);
    void notificarObservadores();
}

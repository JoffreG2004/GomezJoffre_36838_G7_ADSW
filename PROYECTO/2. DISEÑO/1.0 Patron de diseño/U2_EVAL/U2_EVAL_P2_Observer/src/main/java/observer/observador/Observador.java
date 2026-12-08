package observer.observador;

import observer.modelo.Estudiante;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public interface Observador {
    void actualizar(Estudiante estudiante);
}

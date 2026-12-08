package observer.observador;

import observer.modelo.Estudiante;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public class VistaResultado implements Observador {
    @Override
    public void actualizar(Estudiante estudiante) {
        System.out.println("  [VistaResultado] Resultado: " + (estudiante.estaAprobado() ? "Aprobado" : "No aprobado"));
    }
}

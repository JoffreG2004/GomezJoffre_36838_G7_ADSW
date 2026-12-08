package observer.observador;

import observer.modelo.Estudiante;
import java.util.Locale;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public class VistaPromedio implements Observador {
    @Override
    public void actualizar(Estudiante estudiante) {
        System.out.println("  [VistaPromedio] Promedio: " + String.format(Locale.US, "%.2f", estudiante.calcularPromedio()));
    }
}

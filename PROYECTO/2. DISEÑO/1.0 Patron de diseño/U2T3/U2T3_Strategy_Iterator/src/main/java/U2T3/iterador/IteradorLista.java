package U2T3.iterador;

import U2T3.modelo.Estudiante;
import java.util.List;

/**
 * Patron Iterator: Concrete Iterator.
 * Recorre a todos los estudiantes en el orden en que se registraron.
 *
 * @author Grupo 7 - NRC 36838
 */
public class IteradorLista implements IteradorEstudiante {
    private final List<Estudiante> estudiantes;
    private int posicion = 0;

    public IteradorLista(List<Estudiante> estudiantes) {
        this.estudiantes = estudiantes;
    }

    @Override
    public boolean tieneSiguiente() {
        return posicion < estudiantes.size();
    }

    @Override
    public Estudiante siguiente() {
        return estudiantes.get(posicion++);
    }
}

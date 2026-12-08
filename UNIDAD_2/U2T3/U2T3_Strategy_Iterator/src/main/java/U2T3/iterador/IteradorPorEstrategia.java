package U2T3.iterador;

import U2T3.estrategia.EstrategiaReporte;
import U2T3.modelo.Estudiante;
import java.util.List;

/**
 * Patron Iterator: Concrete Iterator.
 * Recorre solo a los estudiantes que pertenecen al grupo de la estrategia elegida.
 *
 * @author Grupo 7 - NRC 36838
 */
public class IteradorPorEstrategia implements IteradorEstudiante {
    private final List<Estudiante> estudiantes;
    private final EstrategiaReporte estrategia;
    private int posicion = 0;

    public IteradorPorEstrategia(List<Estudiante> estudiantes, EstrategiaReporte estrategia) {
        this.estudiantes = estudiantes;
        this.estrategia = estrategia;
        avanzar();
    }

    // Se salta a los estudiantes que no pertenecen al grupo
    private void avanzar() {
        while (posicion < estudiantes.size() && !estrategia.pertenece(estudiantes.get(posicion))) {
            posicion++;
        }
    }

    @Override
    public boolean tieneSiguiente() {
        return posicion < estudiantes.size();
    }

    @Override
    public Estudiante siguiente() {
        Estudiante actual = estudiantes.get(posicion++);
        avanzar();
        return actual;
    }
}

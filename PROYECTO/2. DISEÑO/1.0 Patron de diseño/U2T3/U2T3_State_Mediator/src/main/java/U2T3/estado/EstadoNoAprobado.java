package U2T3.estado;

import U2T3.modelo.Estudiante;

/**
 * Patron State: Concrete State.
 * El estudiante tiene promedio menor a 14. Si al actualizar las notas
 * el promedio llega a 14 o mas, pasa a Aprobado.
 *
 * @author Grupo 7 - NRC 36838
 */
public class EstadoNoAprobado implements EstadoEstudiante {
    @Override
    public String getNombre() {
        return "No aprobado";
    }

    @Override
    public String evaluar(Estudiante estudiante) {
        if (estudiante.getPromedio() < NOTA_PARA_APROBAR) {
            return "se mantiene en No aprobado";
        }
        EstadoEstudiante siguiente = new EstadoAprobado();
        estudiante.setEstado(siguiente);
        estudiante.setResultado(siguiente.getNombre());
        return "pasa de No aprobado a Aprobado";
    }
}

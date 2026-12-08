package U2T3.estado;

import U2T3.modelo.Estudiante;

/**
 * Patron State: Concrete State.
 * El estudiante tiene promedio mayor o igual a 14. Si al actualizar las notas
 * el promedio baja de 14, pasa a No aprobado.
 *
 * @author Grupo 7 - NRC 36838
 */
public class EstadoAprobado implements EstadoEstudiante {
    @Override
    public String getNombre() {
        return "Aprobado";
    }

    @Override
    public String evaluar(Estudiante estudiante) {
        if (estudiante.getPromedio() >= NOTA_PARA_APROBAR) {
            return "se mantiene en Aprobado";
        }
        EstadoEstudiante siguiente = new EstadoNoAprobado();
        estudiante.setEstado(siguiente);
        estudiante.setResultado(siguiente.getNombre());
        return "pasa de Aprobado a No aprobado";
    }
}

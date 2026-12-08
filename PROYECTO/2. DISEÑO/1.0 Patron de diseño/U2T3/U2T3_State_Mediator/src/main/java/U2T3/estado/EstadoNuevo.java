package U2T3.estado;

import U2T3.modelo.Estudiante;

/**
 * Patron State: Concrete State.
 * Estado con el que se crea todo estudiante. En la primera evaluacion pasa a
 * Aprobado si el promedio es mayor o igual a 14, en caso contrario a No aprobado.
 *
 * @author Grupo 7 - NRC 36838
 */
public class EstadoNuevo implements EstadoEstudiante {
    @Override
    public String getNombre() {
        return "Nuevo";
    }

    @Override
    public String evaluar(Estudiante estudiante) {
        EstadoEstudiante siguiente = estudiante.getPromedio() >= NOTA_PARA_APROBAR
                ? new EstadoAprobado() : new EstadoNoAprobado();
        estudiante.setEstado(siguiente);
        estudiante.setResultado(siguiente.getNombre());
        return "pasa de Nuevo a " + siguiente.getNombre();
    }
}

package U2T3.estado;

import U2T3.modelo.Estudiante;

/**
 * Patron State: State.
 * Cada estado sabe que hacer cuando se calcula el promedio del estudiante:
 * decide el resultado y a que estado pasa.
 * Estados: Nuevo, Aprobado y No aprobado.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface EstadoEstudiante {
    double NOTA_PARA_APROBAR = 14.0;

    String getNombre();

    // Revisa el promedio, cambia el estado si hace falta y devuelve el cambio que hubo
    String evaluar(Estudiante estudiante);
}

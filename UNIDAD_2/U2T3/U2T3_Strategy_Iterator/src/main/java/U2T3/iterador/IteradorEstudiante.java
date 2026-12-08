package U2T3.iterador;

import U2T3.modelo.Estudiante;

/**
 * Patron Iterator: Iterator.
 * Permite recorrer a los estudiantes uno por uno sin saber como estan guardados.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface IteradorEstudiante {
    boolean tieneSiguiente();
    Estudiante siguiente();
}

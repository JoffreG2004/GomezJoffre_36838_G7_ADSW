package U2T3.iterador;

import U2T3.estrategia.EstrategiaReporte;

/**
 * Patron Iterator: Aggregate.
 * La coleccion que sabe crear sus propios iteradores: uno para todos los estudiantes
 * y otro que solo visita al grupo de una estrategia de reporte.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface ColeccionEstudiantes {
    IteradorEstudiante crearIterador();
    IteradorEstudiante crearIterador(EstrategiaReporte estrategia);
}

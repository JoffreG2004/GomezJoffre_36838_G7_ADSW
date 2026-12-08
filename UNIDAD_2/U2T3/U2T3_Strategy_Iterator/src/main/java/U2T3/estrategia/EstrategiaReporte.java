package U2T3.estrategia;

import U2T3.modelo.Estudiante;
import java.util.List;

/**
 * Patron Strategy: Strategy.
 * Cada estrategia trabaja con un grupo: General, Aprobados o No aprobados.
 * Sirve para dos cosas: listar (decide que estudiante entra al grupo)
 * y calcular (cantidad, porcentaje y promedio del grupo).
 *
 * @author Grupo 7 - NRC 36838
 */
public interface EstrategiaReporte {
    String getNombre();

    // Regla con la que se decide si el estudiante pertenece al grupo
    String getRegla();

    // Para listar: el iterador usa este metodo para saber a quien visitar
    boolean pertenece(Estudiante estudiante);

    // Para calcular: resumen del grupo frente al total de estudiantes
    String calcular(List<Estudiante> grupo, int total);
}

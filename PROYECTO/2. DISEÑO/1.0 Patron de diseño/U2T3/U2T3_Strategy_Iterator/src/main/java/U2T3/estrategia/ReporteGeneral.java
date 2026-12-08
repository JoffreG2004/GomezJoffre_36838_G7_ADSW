package U2T3.estrategia;

import U2T3.modelo.Estudiante;
import java.util.List;

/**
 * Patron Strategy: Concrete Strategy.
 * Grupo con todos los estudiantes, aprobados y no aprobados.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ReporteGeneral implements EstrategiaReporte {
    @Override
    public String getNombre() {
        return "General";
    }

    @Override
    public String getRegla() {
        return "todos los estudiantes";
    }

    @Override
    public boolean pertenece(Estudiante estudiante) {
        return true;
    }

    @Override
    public String calcular(List<Estudiante> grupo, int total) {
        return CalculoGrupo.resumen(getNombre(), grupo, total);
    }
}

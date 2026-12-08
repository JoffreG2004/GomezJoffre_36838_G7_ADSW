package U2T3.estrategia;

import U2T3.logica.ControlEstudiante;
import U2T3.modelo.Estudiante;
import java.util.List;

/**
 * Patron Strategy: Concrete Strategy.
 * Grupo de los estudiantes con promedio menor a 14.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ReporteNoAprobados implements EstrategiaReporte {
    @Override
    public String getNombre() {
        return "No aprobados";
    }

    @Override
    public String getRegla() {
        return "promedio menor a 14";
    }

    @Override
    public boolean pertenece(Estudiante estudiante) {
        return estudiante.getPromedio() < ControlEstudiante.NOTA_PARA_APROBAR;
    }

    @Override
    public String calcular(List<Estudiante> grupo, int total) {
        return CalculoGrupo.resumen(getNombre(), grupo, total);
    }
}

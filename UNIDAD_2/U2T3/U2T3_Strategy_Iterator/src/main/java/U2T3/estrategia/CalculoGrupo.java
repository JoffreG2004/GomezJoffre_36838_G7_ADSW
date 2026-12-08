package U2T3.estrategia;

import U2T3.modelo.Estudiante;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.List;
import java.util.Locale;

/**
 * Calculo comun de las dos estrategias: cantidad, porcentaje y promedio del grupo.
 * Cada estrategia lo usa con su propio grupo de estudiantes.
 *
 * @author Grupo 7 - NRC 36838
 */
final class CalculoGrupo {
    private CalculoGrupo() {
    }

    static String resumen(String nombre, List<Estudiante> grupo, int total) {
        if (grupo.isEmpty()) {
            return nombre + ": 0 de " + total + " | Promedio del grupo: -";
        }
        BigDecimal suma = BigDecimal.ZERO;
        for (Estudiante e : grupo) {
            suma = suma.add(BigDecimal.valueOf(e.getPromedio()));
        }
        BigDecimal promedio = suma.divide(BigDecimal.valueOf(grupo.size()), 2, RoundingMode.HALF_UP);
        BigDecimal porcentaje = BigDecimal.valueOf(grupo.size() * 100L)
                .divide(BigDecimal.valueOf(total), 2, RoundingMode.HALF_UP);
        return String.format(Locale.US, "%s: %d de %d (%s %%) | Promedio del grupo: %s",
                nombre, grupo.size(), total, porcentaje.toPlainString(), promedio.toPlainString());
    }
}

package U2T3.logica;

import U2T3.datos.RepositorioEstudiante;
import U2T3.estrategia.EstrategiaReporte;
import U2T3.estrategia.ReporteAprobados;
import U2T3.estrategia.ReporteGeneral;
import U2T3.iterador.IteradorEstudiante;
import U2T3.modelo.Estudiante;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Optional;

/**
 * CAPA: Logica de negocio
 * Aplica las reglas de la tabla de requerimientos y hace el CRUD:
 * id obligatorio y unico, apellidos y nombres obligatorios, email con formato usuario@dominio,
 * notas obligatorias entre 0 y 20, promedio calculado con 2 decimales y resultado
 * "Aprobado" si el promedio es mayor o igual a 14, en caso contrario "No aprobado".
 * Patron Strategy: es el contexto, guarda la estrategia elegida (General, Aprobados o No aprobados)
 * y la usa al listar y al generar el reporte: lista a su grupo y calcula su resumen.
 * Patron Iterator: el listado y el reporte se arman recorriendo la coleccion con un iterador.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ControlEstudiante {
    public static final double NOTA_PARA_APROBAR = 14.0;
    // Estrategia que tambien decide el resultado de cada estudiante
    private static final EstrategiaReporte APROBADOS = new ReporteAprobados();
    private static final String FORMATO_EMAIL = "[^@\\s]+@[^@\\s]+\\.[^@\\s]+";

    private final RepositorioEstudiante repositorio = new RepositorioEstudiante();
    private EstrategiaReporte estrategia = new ReporteGeneral();

    public void setEstrategia(EstrategiaReporte estrategia) {
        this.estrategia = estrategia;
    }

    public EstrategiaReporte getEstrategia() {
        return estrategia;
    }

    public IteradorEstudiante crearIterador() {
        return repositorio.crearIterador();
    }

    // Para listar: el iterador solo visita al grupo de la estrategia
    public IteradorEstudiante crearIteradorDelGrupo() {
        return repositorio.crearIterador(estrategia);
    }

    public List<Estudiante> listarGrupo() {
        return recorrer(crearIteradorDelGrupo());
    }

    // Para calcular: la estrategia arma el resumen de su grupo
    public String calcularGrupo() {
        return estrategia.calcular(listarGrupo(), listarTodos().size());
    }

    public String agregar(String id, String apellidos, String nombres, String email,
                          double notaP1, double notaP2, double notaP3) {
        String error = validar(id, apellidos, nombres, email, notaP1, notaP2, notaP3);
        if (error != null) {
            return error;
        }
        if (repositorio.buscarPorId(id.trim()).isPresent()) {
            return "Error: Ya existe un estudiante con el ID " + id.trim() + ".";
        }
        Estudiante estudiante = new Estudiante(id.trim(), apellidos.trim(), nombres.trim(), email.trim(),
                notaP1, notaP2, notaP3);
        calcularPromedio(estudiante);
        repositorio.guardar(estudiante);
        return "Agregado: " + estudiante.getNombreCompleto() + ", promedio " + formato(estudiante.getPromedio())
                + " (" + estudiante.getResultado() + ")";
    }

    public String actualizar(String id, String apellidos, String nombres, String email,
                             double notaP1, double notaP2, double notaP3) {
        String error = validar(id, apellidos, nombres, email, notaP1, notaP2, notaP3);
        if (error != null) {
            return error;
        }
        Optional<Estudiante> encontrado = repositorio.buscarPorId(id.trim());
        if (!encontrado.isPresent()) {
            return "Error: No existe un estudiante con el ID " + id.trim() + ".";
        }
        Estudiante estudiante = encontrado.get();
        estudiante.setApellidos(apellidos.trim());
        estudiante.setNombres(nombres.trim());
        estudiante.setEmail(email.trim());
        estudiante.setNotas(notaP1, notaP2, notaP3);
        calcularPromedio(estudiante);
        return "Actualizado: " + estudiante.getNombreCompleto() + ", promedio " + formato(estudiante.getPromedio())
                + " (" + estudiante.getResultado() + ")";
    }

    public String eliminar(String id) {
        if (id == null || id.trim().isEmpty()) {
            return "Error: El ID es obligatorio.";
        }
        Optional<Estudiante> encontrado = repositorio.buscarPorId(id.trim());
        if (!encontrado.isPresent()) {
            return "Error: No existe un estudiante con el ID " + id.trim() + ".";
        }
        repositorio.eliminar(id.trim());
        return "Eliminado: " + encontrado.get().getNombreCompleto() + " (ID " + id.trim() + ")";
    }

    public Optional<Estudiante> buscar(String id) {
        return repositorio.buscarPorId(id == null ? "" : id.trim());
    }

    public List<Estudiante> listarTodos() {
        return recorrer(crearIterador());
    }

    private List<Estudiante> recorrer(IteradorEstudiante iterador) {
        List<Estudiante> lista = new ArrayList<>();
        while (iterador.tieneSiguiente()) {
            lista.add(iterador.siguiente());
        }
        return lista;
    }

    // Texto corto para el registro del proceso
    public String listar() {
        List<Estudiante> lista = listarTodos();
        if (lista.isEmpty()) {
            return "Listado: no hay estudiantes registrados.";
        }
        int aprobados = 0;
        for (Estudiante e : lista) {
            if ("Aprobado".equals(e.getResultado())) {
                aprobados++;
            }
        }
        return "Listado: " + lista.size() + " estudiantes (Aprobados: " + aprobados
                + ", No aprobados: " + (lista.size() - aprobados) + ")";
    }

    // El reporte sale con la estrategia elegida: su grupo y su calculo
    public String generarReporte() {
        StringBuilder reporte = new StringBuilder(armarReporte(listarGrupo()));
        reporte.append("\nEstrategia: ").append(estrategia.getNombre()).append(" (").append(estrategia.getRegla())
                .append(")\n").append(calcularGrupo());
        return reporte.toString();
    }

    // promedio = (notaP1 + notaP2 + notaP3) / 3 con 2 decimales. El usuario no lo edita.
    private void calcularPromedio(Estudiante estudiante) {
        double suma = estudiante.getNotaP1() + estudiante.getNotaP2() + estudiante.getNotaP3();
        double promedio = BigDecimal.valueOf(suma).divide(BigDecimal.valueOf(3), 2, RoundingMode.HALF_UP).doubleValue();
        estudiante.setPromedio(promedio);
        // Patron Strategy: la estrategia de Aprobados calcula si el estudiante aprueba
        estudiante.setResultado(APROBADOS.pertenece(estudiante) ? "Aprobado" : "No aprobado");
    }

    // Devuelve el primer error encontrado o null si todo esta bien
    private String validar(String id, String apellidos, String nombres, String email,
                           double notaP1, double notaP2, double notaP3) {
        if (id == null || id.trim().isEmpty()) {
            return "Error: El ID es obligatorio.";
        }
        if (apellidos == null || apellidos.trim().isEmpty()) {
            return "Error: Los apellidos son obligatorios.";
        }
        if (nombres == null || nombres.trim().isEmpty()) {
            return "Error: Los nombres son obligatorios.";
        }
        if (email == null || !email.trim().matches(FORMATO_EMAIL)) {
            return "Error: El email es obligatorio y debe tener el formato usuario@dominio.";
        }
        for (double nota : new double[]{notaP1, notaP2, notaP3}) {
            if (!(nota >= 0 && nota <= 20)) { // tambien cubre una nota vacia (NaN)
                return "Error: Las notas son obligatorias y deben estar entre 0 y 20.";
            }
        }
        return null;
    }

    public static String armarReporte(List<Estudiante> lista) {
        StringBuilder reporte = new StringBuilder("REPORTE DE NOTAS - GRUPO 7\n");
        reporte.append(String.format("%-9s %-15s %-12s %6s %6s %6s %8s  %s%n",
                "ID", "Apellidos", "Nombres", "P1", "P2", "P3", "Promedio", "Resultado"));
        int aprobados = 0;
        for (Estudiante e : lista) {
            reporte.append(String.format("%-9s %-15s %-12s %6s %6s %6s %8s  %s%n", e.getId(), e.getApellidos(),
                    e.getNombres(), formato(e.getNotaP1()), formato(e.getNotaP2()), formato(e.getNotaP3()),
                    formato(e.getPromedio()), e.getResultado()));
            if ("Aprobado".equals(e.getResultado())) {
                aprobados++;
            }
        }
        reporte.append("Total: ").append(lista.size()).append(" | Aprobados: ").append(aprobados)
                .append(" | No aprobados: ").append(lista.size() - aprobados).append("\n");
        reporte.append("Aprueba con promedio mayor o igual a 14");
        return reporte.toString();
    }

    public static String formato(double valor) {
        return String.format(Locale.US, "%.2f", valor);
    }
}

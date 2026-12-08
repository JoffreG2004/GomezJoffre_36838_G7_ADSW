package proxy.servicio;

import proxy.modelo.Estudiante;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.ArrayList;
import java.util.List;

/**
 * Patron Proxy
 * @author Joffre Gómez
 */
class EstudianteServicioReal implements EstudianteServicio {
    static final double NOTA_APROBACION = 14.0;
    private final List<Estudiante> estudiantes = new ArrayList<>();

    @Override
    public Estudiante registrar(Estudiante estudiante) {
        System.out.println("  [Servicio real] Registrando a " + estudiante.getApellidos() + " " + estudiante.getNombres());
        completarCalculo(estudiante);
        estudiantes.add(estudiante);
        return estudiante;
    }

    @Override
    public Estudiante consultar(String id) {
        for (Estudiante e : estudiantes) {
            if (e.getId().equals(id)) {
                return e;
            }
        }
        return null;
    }

    @Override
    public List<Estudiante> listar() {
        return new ArrayList<>(estudiantes);
    }

    @Override
    public Estudiante actualizar(Estudiante estudiante) {
        System.out.println("  [Servicio real] Actualizando al estudiante con ID " + estudiante.getId());
        estudiantes.removeIf(e -> e.getId().equals(estudiante.getId()));
        completarCalculo(estudiante);
        estudiantes.add(estudiante);
        return estudiante;
    }

    @Override
    public boolean eliminar(String id) {
        System.out.println("  [Servicio real] Eliminando al estudiante con ID " + id);
        return estudiantes.removeIf(e -> e.getId().equals(id));
    }

    public double calcularPromedio(double notaP1, double notaP2, double notaP3) {
        BigDecimal suma = BigDecimal.valueOf(notaP1).add(BigDecimal.valueOf(notaP2)).add(BigDecimal.valueOf(notaP3));
        return suma.divide(BigDecimal.valueOf(3), 2, RoundingMode.HALF_UP).doubleValue();
    }

    public boolean estaAprobado(double promedio) {
        return promedio >= NOTA_APROBACION;
    }

    private void completarCalculo(Estudiante e) {
        double promedio = calcularPromedio(e.getNotaP1(), e.getNotaP2(), e.getNotaP3());
        e.setPromedio(promedio);
        e.setResultado(estaAprobado(promedio) ? "Aprobado" : "No aprobado");
    }
}

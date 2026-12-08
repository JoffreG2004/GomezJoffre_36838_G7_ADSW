package U2T2.implementacion;

import U2T2.modelo.Estudiante;
import java.util.List;
import java.util.Optional;

/**
 * Implementor del patron Bridge.
 * Declara las operaciones concretas de persistencia.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface EstudianteRepositorio {
    boolean crear(Estudiante estudiante);

    List<Estudiante> listar();

    Optional<Estudiante> buscarPorId(String id);

    boolean actualizar(String id, String nombres, int edad);

    boolean eliminar(String id);
}

package proxy.servicio;

import proxy.modelo.Estudiante;
import java.util.List;

/**
 * Patron Proxy
 * @author Joffre Gómez
 */
public interface EstudianteServicio {
    static EstudianteServicio crear() {
        return new EstudianteServicioProxy();
    }

    Estudiante registrar(Estudiante estudiante);
    Estudiante consultar(String id);
    List<Estudiante> listar();
    Estudiante actualizar(Estudiante estudiante);
    boolean eliminar(String id);
}

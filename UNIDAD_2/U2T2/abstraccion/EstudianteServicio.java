package U2T2.abstraccion;

import U2T2.implementacion.EstudianteRepositorio;
import U2T2.modelo.Estudiante;
import U2T2.traza.Traza;
import java.util.List;
import java.util.Optional;

/**
 * Abstraction del patron Bridge.
 * Define las operaciones generales del CRUD que usa la presentacion y
 * guarda la referencia al Implementor (el puente).
 *
 * @author Grupo 7 - NRC 36838
 */
public abstract class EstudianteServicio {
    protected final EstudianteRepositorio repositorio;

    public EstudianteServicio(EstudianteRepositorio repositorio) {
        this.repositorio = repositorio;
        Traza.registrar(Traza.BRIDGE, "PUENTE_CREAR", "Creando el puente: " + getClass().getSimpleName() + " recibe "
                + repositorio.getClass().getSimpleName() + " por el constructor");
        Traza.registrar(Traza.BRIDGE, "PUENTE_CREAR", "El puente queda guardado en el atributo repositorio");
    }

    public abstract boolean crearEstudiante(String id, String nombres, int edad);

    public abstract List<Estudiante> listarEstudiantes();

    public abstract Optional<Estudiante> buscarEstudiante(String id);

    public abstract boolean actualizarEstudiante(String id, String nombres, int edad);

    public abstract boolean eliminarEstudiante(String id);
}

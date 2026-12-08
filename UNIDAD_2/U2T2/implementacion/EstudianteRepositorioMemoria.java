package U2T2.implementacion;

import U2T2.modelo.Estudiante;
import U2T2.traza.Traza;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * Concrete Implementor del patron Bridge.
 * Guarda, busca, actualiza y elimina estudiantes en una lista en memoria.
 *
 * @author Grupo 7 - NRC 36838
 */
public class EstudianteRepositorioMemoria implements EstudianteRepositorio {
    private final List<Estudiante> estudiantes = new ArrayList<>();

    @Override
    public boolean crear(Estudiante estudiante) {
        if (buscarPorId(estudiante.getId()).isPresent()) {
            return false;
        }
        estudiantes.add(estudiante);
        Traza.registrar(Traza.BRIDGE, "REPOSITORIO>DATOS", "Implementación: guardó a " + estudiante.getNombre()
                + " en la lista (" + estudiantes.size() + " en total)");
        return true;
    }

    @Override
    public List<Estudiante> listar() {
        Traza.registrar(Traza.BRIDGE, "REPOSITORIO>DATOS", "Implementación: devuelve " + estudiantes.size()
                + " estudiante(s)");
        return new ArrayList<>(estudiantes);
    }

    @Override
    public Optional<Estudiante> buscarPorId(String id) {
        for (Estudiante estudiante : estudiantes) {
            if (estudiante.getId().equals(id)) {
                return Optional.of(estudiante);
            }
        }
        return Optional.empty();
    }

    @Override
    public boolean actualizar(String id, String nombres, int edad) {
        Optional<Estudiante> encontrado = buscarPorId(id);
        if (encontrado.isPresent()) {
            encontrado.get().setNombre(nombres);
            encontrado.get().setEdad(edad);
            Traza.registrar(Traza.BRIDGE, "REPOSITORIO>DATOS", "Implementación: cambió nombre y edad de " + id);
            return true;
        }
        return false;
    }

    @Override
    public boolean eliminar(String id) {
        boolean eliminado = estudiantes.removeIf(estudiante -> estudiante.getId().equals(id));
        if (eliminado) {
            Traza.registrar(Traza.BRIDGE, "REPOSITORIO>DATOS", "Implementación: quitó a " + id + " de la lista");
        }
        return eliminado;
    }
}

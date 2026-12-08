package U2T3.datos;

import U2T3.estrategia.EstrategiaReporte;
import U2T3.iterador.ColeccionEstudiantes;
import U2T3.iterador.IteradorEstudiante;
import U2T3.iterador.IteradorLista;
import U2T3.iterador.IteradorPorEstrategia;
import U2T3.modelo.Estudiante;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * CAPA: Datos
 * Guarda los estudiantes en una lista en memoria. No valida nada.
 * Patron Iterator: Concrete Aggregate. Crea los iteradores que recorren la lista.
 *
 * @author Grupo 7 - NRC 36838
 */
public class RepositorioEstudiante implements ColeccionEstudiantes {
    private final List<Estudiante> estudiantes = new ArrayList<>();

    public void guardar(Estudiante estudiante) {
        estudiantes.add(estudiante);
    }

    public Optional<Estudiante> buscarPorId(String id) {
        for (Estudiante estudiante : estudiantes) {
            if (estudiante.getId().equals(id)) {
                return Optional.of(estudiante);
            }
        }
        return Optional.empty();
    }

    public boolean eliminar(String id) {
        return estudiantes.removeIf(estudiante -> estudiante.getId().equals(id));
    }

    public List<Estudiante> listarTodos() {
        return new ArrayList<>(estudiantes);
    }

    @Override
    public IteradorEstudiante crearIterador() {
        return new IteradorLista(new ArrayList<>(estudiantes));
    }

    @Override
    public IteradorEstudiante crearIterador(EstrategiaReporte estrategia) {
        return new IteradorPorEstrategia(new ArrayList<>(estudiantes), estrategia);
    }
}

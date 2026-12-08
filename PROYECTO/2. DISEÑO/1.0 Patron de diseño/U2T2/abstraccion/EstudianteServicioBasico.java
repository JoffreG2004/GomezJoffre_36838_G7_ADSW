package U2T2.abstraccion;

import U2T2.implementacion.EstudianteRepositorio;
import U2T2.modelo.Estudiante;
import U2T2.traza.Traza;
import java.util.List;
import java.util.Optional;

/**
 * Refined Abstraction del patron Bridge.
 * Aplica las reglas basicas de validacion y delega el almacenamiento
 * al repositorio que recibe.
 *
 * @author Grupo 7 - NRC 36838
 */
public class EstudianteServicioBasico extends EstudianteServicio {

    public EstudianteServicioBasico(EstudianteRepositorio repositorio) {
        super(repositorio);
    }

    @Override
    public boolean crearEstudiante(String id, String nombres, int edad) {
        id = normalizarId(id);
        Traza.registrar(Traza.BRIDGE, "CONTROL>SERVICIO", "Abstracción: el servicio revisa los datos de " + id);
        if (!datosValidos(id, nombres, edad)) {
            return false;
        }
        Traza.registrar(Traza.BRIDGE, "PUENTE", "Cruzando el puente: repositorio.crear(" + id + ")");
        return repositorio.crear(new Estudiante(id, nombres.trim(), edad));
    }

    @Override
    public List<Estudiante> listarEstudiantes() {
        Traza.registrar(Traza.BRIDGE, "PUENTE", "Cruzando el puente: repositorio.listar()");
        return repositorio.listar();
    }

    @Override
    public Optional<Estudiante> buscarEstudiante(String id) {
        Traza.registrar(Traza.BRIDGE, "PUENTE", "Cruzando el puente: repositorio.buscarPorId(" + normalizarId(id) + ")");
        return repositorio.buscarPorId(normalizarId(id));
    }

    @Override
    public boolean actualizarEstudiante(String id, String nombres, int edad) {
        id = normalizarId(id);
        Traza.registrar(Traza.BRIDGE, "CONTROL>SERVICIO", "Abstracción: el servicio revisa los datos de " + id);
        if (!datosValidos(id, nombres, edad)) {
            return false;
        }
        Traza.registrar(Traza.BRIDGE, "PUENTE", "Cruzando el puente: repositorio.actualizar(" + id + ")");
        return repositorio.actualizar(id, nombres.trim(), edad);
    }

    @Override
    public boolean eliminarEstudiante(String id) {
        id = normalizarId(id);
        if (!id.matches(FORMATO_ID)) {
            return false;
        }
        Traza.registrar(Traza.BRIDGE, "PUENTE", "Cruzando el puente: repositorio.eliminar(" + id + ")");
        return repositorio.eliminar(id);
    }

    // ID: letra L seguida de 8 numeros (ejemplo: L00043903)
    private static final String FORMATO_ID = "L[0-9]{8}";
    // Nombre: solo letras (con tildes y enie) y espacios
    private static final String FORMATO_NOMBRE = "[A-Za-zÁÉÍÓÚÜÑáéíóúüñ ]+";

    // Reglas basicas: ID con formato L + 8 numeros, nombre con letras y edad entre 1 y 120
    private boolean datosValidos(String id, String nombres, int edad) {
        return id.matches(FORMATO_ID) && nombres != null && nombres.trim().matches(FORMATO_NOMBRE)
                && edad > 0 && edad <= 120;
    }

    // Quita los espacios de los extremos (la L debe ser mayuscula)
    private String normalizarId(String id) {
        return id == null ? "" : id.trim();
    }
}

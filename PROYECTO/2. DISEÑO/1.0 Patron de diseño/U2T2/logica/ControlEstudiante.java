package U2T2.logica;

import U2T2.abstraccion.EstudianteServicio;
import U2T2.abstraccion.EstudianteServicioBasico;
import U2T2.implementacion.EstudianteRepositorioMemoria;
import U2T2.modelo.Estudiante;
import U2T2.observador.ObservadorEstudiante;
import U2T2.observador.SujetoEstudiante;
import U2T2.traza.Traza;
import java.util.ArrayList;
import java.util.List;

/**
 * CAPA: Logica de negocio
 * Responsabilidad: validar los datos, aplicar la regla academica y
 * coordinar las operaciones del CRUD.
 * Patron Bridge: guarda los estudiantes a traves de EstudianteServicio (abstraccion),
 * que delega en EstudianteRepositorio (implementacion).
 * Patron Observer: es el sujeto, avisa a sus observadores cuando la lista cambia.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ControlEstudiante implements SujetoEstudiante {
    private final List<ObservadorEstudiante> observadores = new ArrayList<>();
    // Bridge: se elige la implementacion y se entrega a la abstraccion
    private final EstudianteServicio servicio =
            new EstudianteServicioBasico(new EstudianteRepositorioMemoria());

    @Override
    public void agregarObservador(ObservadorEstudiante observador) {
        observadores.add(observador);
        Traza.registrar(Traza.OBSERVER, "FACHADA>SUJETO", observador.getClass().getSimpleName() + " quedó suscrito como observador (total: "
                + observadores.size() + ")");
    }

    @Override
    public void quitarObservador(ObservadorEstudiante observador) {
        observadores.remove(observador);
    }

    @Override
    public void notificarObservadores() {
        Traza.registrar(Traza.OBSERVER, "SUJETO", "ControlEstudiante (sujeto) detectó un cambio y avisa a "
                + observadores.size() + " observador(es)");
        for (ObservadorEstudiante observador : observadores) {
            Traza.registrar(Traza.OBSERVER, "SUJETO>OBSERVADOR", "El sujeto llama a " + observador.getClass().getSimpleName() + ".actualizar()");
            observador.actualizar();
        }
    }

    // Formato del ID: letra L seguida de 8 numeros (ejemplo: L00043903)
    private static final String FORMATO_ID = "L[0-9]{8}";
    // Nombre: solo letras (con tildes y enie) y espacios
    private static final String FORMATO_NOMBRE = "[A-Za-zÁÉÍÓÚÜÑáéíóúüñ ]+";
    private static final int EDAD_MAXIMA = 120;

    // RF-01: Registrar estudiante
    public String agregarEstudiante(String id, String nombre, int edad) {
        id = normalizarId(id);
        String error = obtenerErrorDatos(id, nombre, edad);
        if (error != null) {
            return error;
        }
        if (servicio.buscarEstudiante(id).isPresent()) {
            return "Error: Ya existe un estudiante con el ID " + id + ".";
        }
        Estudiante estudiante = new Estudiante(id, nombre.trim(), edad);
        // Solo se avisa a los observadores si el servicio guardo al estudiante
        if (!servicio.crearEstudiante(estudiante.getId(), estudiante.getNombre(), estudiante.getEdad())) {
            return "Error: No se pudo guardar al estudiante.";
        }
        notificarObservadores();
        return "Agregado exitosamente: " + estudiante.getNombre();
    }

    // RF-04: Consultar todos los estudiantes
    public List<Estudiante> listarTodos() {
        return servicio.listarEstudiantes();
    }

    // RF-02: Actualizar estudiante
    public String actualizarEstudiante(String id, String nuevoNombre, int nuevaEdad) {
        id = normalizarId(id);
        if (!esIdValido(id)) {
            return mensajeIdInvalido();
        }
        if (!servicio.buscarEstudiante(id).isPresent()) {
            return "Error: No existe un estudiante con el ID " + id + ".";
        }
        String error = obtenerErrorDatos(id, nuevoNombre, nuevaEdad);
        if (error != null) {
            return error;
        }
        if (!servicio.actualizarEstudiante(id, nuevoNombre.trim(), nuevaEdad)) {
            return "Error: No se pudo actualizar al estudiante.";
        }
        notificarObservadores();
        return "Actualizado exitosamente: ID " + id;
    }

    // RF-03: Eliminar estudiante
    public String eliminarEstudiante(String id) {
        id = normalizarId(id);
        if (!esIdValido(id)) {
            return mensajeIdInvalido();
        }
        Estudiante estudiante = servicio.buscarEstudiante(id).orElse(null);
        if (estudiante == null) {
            return "Error: No existe un estudiante con el ID " + id + ".";
        }
        if (!cumpleReglaEliminacion(estudiante)) {
            return "Error: Regla academica, no se puede eliminar a '" + estudiante.getNombre()
                    + "' porque es menor de 18 anios (Edad: " + estudiante.getEdad() + ").";
        }
        if (!servicio.eliminarEstudiante(id)) {
            return "Error: No se pudo eliminar al estudiante.";
        }
        notificarObservadores();
        return "Eliminado exitosamente: " + estudiante.getNombre() + " (ID " + id + ")";
    }

    // RF-05: Validar datos obligatorios
    // Devuelve el mensaje del primer dato que no cumple, o null si todo esta bien
    private String obtenerErrorDatos(String id, String nombre, int edad) {
        if (!esIdValido(id)) {
            return mensajeIdInvalido();
        }
        if (nombre == null || nombre.trim().isEmpty() || !nombre.trim().matches(FORMATO_NOMBRE)) {
            return "Error: El Nombre es obligatorio y solo puede tener letras y espacios.";
        }
        if (edad <= 0 || edad > EDAD_MAXIMA) {
            return "Error: La Edad debe estar entre 1 y " + EDAD_MAXIMA + ".";
        }
        return null;
    }

    // Quita los espacios de los extremos (la L debe ser mayuscula)
    private String normalizarId(String id) {
        return id == null ? "" : id.trim();
    }

    private boolean esIdValido(String id) {
        return id.matches(FORMATO_ID);
    }

    private String mensajeIdInvalido() {
        return "Error: El ID es obligatorio y debe ser la letra L seguida de 8 numeros (ejemplo: L00043903).";
    }

    // Regla academica: solo se elimina a estudiantes de 18 anios o mas
    private boolean cumpleReglaEliminacion(Estudiante estudiante) {
        return estudiante.getEdad() >= 18;
    }
}

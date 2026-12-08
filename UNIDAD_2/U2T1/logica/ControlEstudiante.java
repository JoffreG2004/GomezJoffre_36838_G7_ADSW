package U2T1.logica;

import U2T1.datos.RepositorioEstudiante;
import U2T1.modelo.Estudiante;
import java.util.List;

/**
 * CAPA: Logica de negocio
 * Responsabilidad: validar los datos, aplicar la regla academica y
 * coordinar las operaciones del CRUD con la capa de datos.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ControlEstudiante {
    private final RepositorioEstudiante repo = new RepositorioEstudiante();

    // Formato del ID: solo letras y numeros, de 1 a 10 caracteres (ejemplo: L00001345)
    private static final String FORMATO_ID = "[A-Z0-9]{1,10}";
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
        if (repo.existeId(id)) {
            return "Error: Ya existe un estudiante con el ID " + id + ".";
        }
        Estudiante estudiante = new Estudiante(id, nombre.trim(), edad);
        repo.guardar(estudiante);
        return "Agregado exitosamente: " + estudiante.getNombre();
    }

    // RF-04: Consultar todos los estudiantes
    public List<Estudiante> listarTodos() {
        return repo.listarTodos();
    }

    // RF-02: Actualizar estudiante
    public String actualizarEstudiante(String id, String nuevoNombre, int nuevaEdad) {
        id = normalizarId(id);
        if (!esIdValido(id)) {
            return mensajeIdInvalido();
        }
        if (repo.buscarPorId(id) == null) {
            return "Error: No existe un estudiante con el ID " + id + ".";
        }
        String error = obtenerErrorDatos(id, nuevoNombre, nuevaEdad);
        if (error != null) {
            return error;
        }
        repo.actualizar(new Estudiante(id, nuevoNombre.trim(), nuevaEdad));
        return "Actualizado exitosamente: ID " + id;
    }

    // RF-03: Eliminar estudiante
    public String eliminarEstudiante(String id) {
        id = normalizarId(id);
        if (!esIdValido(id)) {
            return mensajeIdInvalido();
        }
        Estudiante estudiante = repo.buscarPorId(id);
        if (estudiante == null) {
            return "Error: No existe un estudiante con el ID " + id + ".";
        }
        if (!cumpleReglaEliminacion(estudiante)) {
            return "Error: Regla academica, no se puede eliminar a '" + estudiante.getNombre()
                    + "' porque es menor de 18 anios (Edad: " + estudiante.getEdad() + ").";
        }
        repo.eliminar(id);
        return "Eliminado exitosamente: " + estudiante.getNombre() + " (ID " + id + ")";
    }

    // RF-05: Validar datos obligatorios
    public boolean validarDatos(String id, String nombre, int edad) {
        return obtenerErrorDatos(normalizarId(id), nombre, edad) == null;
    }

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

    // Quita espacios y pasa el ID a mayusculas para que l00001345 y L00001345 sean el mismo
    private String normalizarId(String id) {
        return id == null ? "" : id.trim().toUpperCase();
    }

    private boolean esIdValido(String id) {
        return id.matches(FORMATO_ID);
    }

    private String mensajeIdInvalido() {
        return "Error: El ID es obligatorio y debe tener de 1 a 10 letras o numeros, sin espacios ni simbolos (ejemplo: L00001345).";
    }

    // Regla academica: solo se elimina a estudiantes mayores de edad
    private boolean cumpleReglaEliminacion(Estudiante estudiante) {
        return estudiante.getEdad() >= 18;
    }
}

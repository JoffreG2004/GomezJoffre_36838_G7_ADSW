package U2T2.fachada;

import U2T2.logica.ControlEstudiante;
import U2T2.modelo.Estudiante;
import U2T2.observador.ObservadorEstudiante;
import U2T2.traza.Traza;
import java.util.List;

/**
 * Facade del patron Fachada.
 * Es la unica puerta que usa la presentacion para el CRUD de U2T1.
 * Oculta la logica (ControlEstudiante) y el servicio del Bridge.
 *
 * @author Grupo 7 - NRC 36838
 */
public class FachadaEstudiante {
    private final ControlEstudiante control = new ControlEstudiante();

    // RF-01: Registrar estudiante
    public String agregarEstudiante(String id, String nombre, int edad) {
        Traza.registrar(Traza.FACHADA, "PANTALLA>FACHADA", "La pantalla llama a fachada.agregarEstudiante(\"" + id + "\")");
        Traza.registrar(Traza.FACHADA, "FACHADA>CONTROL", "La fachada delega en ControlEstudiante para crear al estudiante");
        Traza.registrar(Traza.FACHADA, "CONTROL>SERVICIO", "Detrás de la fachada, ControlEstudiante valida y usa el servicio");
        String respuesta = control.agregarEstudiante(id, nombre, edad);
        Traza.registrar(Traza.FACHADA, "FACHADA>PANTALLA", "La fachada devuelve la respuesta a la pantalla");
        return respuesta;
    }

    // RF-02: Actualizar estudiante
    public String actualizarEstudiante(String id, String nombre, int edad) {
        Traza.registrar(Traza.FACHADA, "PANTALLA>FACHADA", "La pantalla llama a fachada.actualizarEstudiante(\"" + id + "\")");
        Traza.registrar(Traza.FACHADA, "FACHADA>CONTROL", "La fachada delega en ControlEstudiante para actualizar al estudiante");
        Traza.registrar(Traza.FACHADA, "CONTROL>SERVICIO", "Detrás de la fachada, ControlEstudiante valida y usa el servicio");
        String respuesta = control.actualizarEstudiante(id, nombre, edad);
        Traza.registrar(Traza.FACHADA, "FACHADA>PANTALLA", "La fachada devuelve la respuesta a la pantalla");
        return respuesta;
    }

    // RF-03: Eliminar estudiante
    public String eliminarEstudiante(String id) {
        Traza.registrar(Traza.FACHADA, "PANTALLA>FACHADA", "La pantalla llama a fachada.eliminarEstudiante(\"" + id + "\")");
        Traza.registrar(Traza.FACHADA, "FACHADA>CONTROL", "La fachada delega en ControlEstudiante para eliminar al estudiante");
        Traza.registrar(Traza.FACHADA, "CONTROL>SERVICIO", "Detrás de la fachada, ControlEstudiante valida y usa el servicio");
        String respuesta = control.eliminarEstudiante(id);
        Traza.registrar(Traza.FACHADA, "FACHADA>PANTALLA", "La fachada devuelve la respuesta a la pantalla");
        return respuesta;
    }

    // RF-04: Mostrar estudiantes
    public List<Estudiante> listarTodos() {
        Traza.registrar(Traza.FACHADA, "PANTALLA>FACHADA", "La pantalla llama a fachada.listarTodos()");
        Traza.registrar(Traza.FACHADA, "FACHADA>CONTROL", "La fachada delega en ControlEstudiante para consultar la lista");
        List<Estudiante> lista = control.listarTodos();
        Traza.registrar(Traza.FACHADA, "FACHADA>PANTALLA", "La fachada devuelve " + lista.size() + " estudiante(s) a la pantalla");
        return lista;
    }

    // Patron Observer: la presentacion se suscribe a los cambios a traves de la fachada
    public void suscribir(ObservadorEstudiante observador) {
        Traza.registrar(Traza.FACHADA, "PANTALLA>FACHADA", "La pantalla llama a fachada.suscribir() y la fachada lo pasa a ControlEstudiante");
        control.agregarObservador(observador);
    }
}

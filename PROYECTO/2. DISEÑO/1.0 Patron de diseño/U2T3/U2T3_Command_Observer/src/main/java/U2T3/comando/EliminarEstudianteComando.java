package U2T3.comando;

import U2T3.logica.ControlEstudiante;

/**
 * Patron Command: Concrete Command.
 * Elimina un estudiante por su ID.
 * El receptor es ControlEstudiante.
 *
 * @author Grupo 7 - NRC 36838
 */
public class EliminarEstudianteComando implements Comando {
    private final ControlEstudiante control;
    private final String id;

    public EliminarEstudianteComando(ControlEstudiante control, String id) {
        this.control = control;
        this.id = id;
    }

    @Override
    public String ejecutar() {
        return control.eliminar(id);
    }

    @Override
    public String getDescripcion() {
        return "Eliminar estudiante con ID " + id;
    }
}

package U2T3.comando;

import U2T3.logica.ControlEstudiante;

/**
 * Patron Command: Concrete Command.
 * Lista los estudiantes registrados.
 * El receptor es ControlEstudiante.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ListarEstudiantesComando implements Comando {
    private final ControlEstudiante control;

    public ListarEstudiantesComando(ControlEstudiante control) {
        this.control = control;
    }

    @Override
    public String ejecutar() {
        return control.listar();
    }

    @Override
    public String getDescripcion() {
        return "Listar estudiantes";
    }
}

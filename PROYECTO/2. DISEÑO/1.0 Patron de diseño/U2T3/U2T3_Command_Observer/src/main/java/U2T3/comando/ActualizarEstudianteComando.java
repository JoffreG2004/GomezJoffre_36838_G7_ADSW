package U2T3.comando;

import U2T3.logica.ControlEstudiante;

/**
 * Patron Command: Concrete Command.
 * Cambia los datos y las notas de un estudiante que ya existe.
 * El receptor es ControlEstudiante.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ActualizarEstudianteComando implements Comando {
    private final ControlEstudiante control;
    private final String id;
    private final String apellidos;
    private final String nombres;
    private final String email;
    private final double notaP1;
    private final double notaP2;
    private final double notaP3;

    public ActualizarEstudianteComando(ControlEstudiante control, String id, String apellidos, String nombres, String email,
                                       double notaP1, double notaP2, double notaP3) {
        this.control = control;
        this.id = id;
        this.apellidos = apellidos;
        this.nombres = nombres;
        this.email = email;
        this.notaP1 = notaP1;
        this.notaP2 = notaP2;
        this.notaP3 = notaP3;
    }

    @Override
    public String ejecutar() {
        return control.actualizar(id, apellidos, nombres, email, notaP1, notaP2, notaP3);
    }

    @Override
    public String getDescripcion() {
        return "Actualizar " + (apellidos + " " + nombres).trim() + " (ID " + id + ")";
    }
}

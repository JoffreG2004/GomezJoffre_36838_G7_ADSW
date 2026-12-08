package U2T3.comando;

import U2T3.logica.ControlEstudiante;

/**
 * Patron Command: Concrete Command.
 * Arma el reporte final con todos los estudiantes.
 *
 * @author Grupo 7 - NRC 36838
 */
public class GenerarReporteComando implements Comando {
    private final ControlEstudiante control;

    public GenerarReporteComando(ControlEstudiante control) {
        this.control = control;
    }

    @Override
    public String ejecutar() {
        return control.generarReporte();
    }

    @Override
    public String getDescripcion() {
        return "Generar reporte final";
    }
}

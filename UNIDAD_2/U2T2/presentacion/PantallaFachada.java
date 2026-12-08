package U2T2.presentacion;

import U2T2.presentacion.DiagramaPatron.Icono;
import U2T2.traza.Traza;
import java.awt.Color;
import javax.swing.SwingUtilities;

/**
 * CAPA: Presentacion
 * Pantalla del patron Fachada: muestra como la pantalla solo habla con
 * FachadaEstudiante y como esta delega el trabajo en ControlEstudiante.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PantallaFachada extends PantallaPatron {
    private static final Color COLOR = new Color(0x2E, 0x8B, 0x57);

    public PantallaFachada() {
        super(Traza.FACHADA, "La pantalla solo habla con FachadaEstudiante, que delega el trabajo en el subsistema.",
                COLOR, crearDiagrama());
    }

    private static DiagramaPatron crearDiagrama() {
        return new DiagramaPatron(COLOR)
                .nodo("PANTALLA", "Cliente", "PantallaFachada", Icono.PANTALLA, 0.13, 0.52)
                .nodo("FACHADA", "Fachada", "FachadaEstudiante", Icono.PUERTA, 0.44, 0.52)
                .nodo("CONTROL", "Lógica", "ControlEstudiante", Icono.ENGRANAJE, 0.81, 0.28)
                .nodo("SERVICIO", "Servicio y datos", "Bridge", Icono.BASE_DATOS, 0.81, 0.78)
                .grupo("Subsistema oculto", "CONTROL", "SERVICIO")
                .flecha("PANTALLA", "FACHADA", "pide")
                .flecha("FACHADA", "CONTROL", "delega")
                .flecha("CONTROL", "SERVICIO", "usa");
    }

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> new PantallaFachada().setVisible(true));
    }
}

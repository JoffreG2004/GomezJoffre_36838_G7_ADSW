package U2T2.presentacion;

import U2T2.presentacion.DiagramaPatron.Icono;
import U2T2.traza.Traza;
import java.awt.Color;
import javax.swing.SwingUtilities;

/**
 * CAPA: Presentacion
 * Pantalla del patron Observer: muestra la suscripcion, el aviso que envia
 * ControlEstudiante (sujeto) y la reaccion de esta pantalla (observador).
 *
 * @author Grupo 7 - NRC 36838
 */
public class PantallaObserver extends PantallaPatron {
    private static final Color COLOR = new Color(0x7D, 0x3C, 0x98);
    private boolean avisoRecibido;

    public PantallaObserver() {
        super(Traza.OBSERVER, "ControlEstudiante (sujeto) avisa a los observadores suscritos cuando los datos cambian.",
                COLOR, crearDiagrama());
    }

    private static DiagramaPatron crearDiagrama() {
        return new DiagramaPatron(COLOR)
                .nodo("OBSERVADOR", "Observador", "PantallaObserver", Icono.PANTALLA, 0.14, 0.42)
                .nodo("FACHADA", "Fachada", "FachadaEstudiante", Icono.PUERTA, 0.50, 0.24)
                .nodo("SUJETO", "Sujeto", "ControlEstudiante", Icono.CAMPANA, 0.86, 0.42)
                .flecha("OBSERVADOR", "FACHADA", "suscribir()")
                .flecha("FACHADA", "SUJETO", "agregar\nObservador()")
                .curva("SUJETO", "OBSERVADOR", "actualizar()");
    }

    // Se marca que llego el aviso y la tabla se recarga
    @Override
    public void actualizar() {
        avisoRecibido = true;
        super.actualizar();
    }

    // Si la operacion no cambio los datos, el sujeto no avisa y se indica en el recuadro
    @Override
    protected void despuesDeOperacion() {
        if (!avisoRecibido) {
            panel.agregarPaso("SUJETO", "No hubo cambios en los datos, por eso el sujeto no avisó a ningún observador");
        }
        avisoRecibido = false;
    }

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> new PantallaObserver().setVisible(true));
    }
}

package U2T2.presentacion;

import U2T2.presentacion.DiagramaPatron.Icono;
import U2T2.traza.Traza;
import java.awt.Color;
import javax.swing.SwingUtilities;

/**
 * CAPA: Presentacion
 * Pantalla del patron Bridge: muestra como se crea el puente y como el servicio
 * (abstraccion) lo cruza para llegar al repositorio (implementacion).
 *
 * @author Grupo 7 - NRC 36838
 */
public class PantallaBridge extends PantallaPatron {
    private static final Color COLOR = new Color(0x2F, 0x6F, 0xB3);

    public PantallaBridge() {
        super(Traza.BRIDGE, "El servicio (abstracción) llega al repositorio (implementación) por medio del puente.",
                COLOR, crearDiagrama());
    }

    private static DiagramaPatron crearDiagrama() {
        return new DiagramaPatron(COLOR)
                .nodo("CONTROL", "Cliente", "ControlEstudiante", Icono.ENGRANAJE, 0.15, 0.77)
                .nodo("SERVICIO", "Abstracción", "EstudianteServicio\nBasico", Icono.PORTAPAPELES, 0.15, 0.25)
                .nodo("REPOSITORIO", "Implementación", "EstudianteRepositorio\nMemoria", Icono.CAJA, 0.80, 0.25)
                .nodo("DATOS", "Datos", "Lista en memoria", Icono.BASE_DATOS, 0.80, 0.77)
                .flecha("CONTROL", "SERVICIO", "usa")
                .puente("SERVICIO", "REPOSITORIO", "puente: atributo repositorio")
                .flecha("REPOSITORIO", "DATOS", "guarda y lee");
    }

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> new PantallaBridge().setVisible(true));
    }
}

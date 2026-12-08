package U2T3.presentacion;

import javax.swing.*;
import java.awt.*;

/**
 * CAPA: Presentacion
 * Muestra el reporte final.
 *
 * @author Grupo 7 - NRC 36838
 */
class PanelReporte extends JPanel {
    private final JTextArea texto = new JTextArea("El reporte aparece aquí al presionar Generar reporte.");

    PanelReporte() {
        Estilo.tarjeta(this, null);
        texto.setEditable(false);
        texto.setFont(new Font(Font.MONOSPACED, Font.PLAIN, 12));
        texto.setForeground(Estilo.AZUL_OSCURO);
        add(Estilo.scroll(texto, 840, 170), BorderLayout.CENTER);
    }

    void mostrar(String reporte) {
        texto.setText(reporte);
        texto.setCaretPosition(0);
    }
}

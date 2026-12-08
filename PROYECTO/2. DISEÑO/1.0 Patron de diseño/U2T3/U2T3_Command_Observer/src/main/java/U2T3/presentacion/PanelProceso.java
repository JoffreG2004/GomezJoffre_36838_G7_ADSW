package U2T3.presentacion;

import javax.swing.*;
import java.awt.*;
import java.util.HashMap;
import java.util.Map;

/**
 * CAPA: Presentacion
 * Lista que muestra en vivo lo que se esta haciendo. Cada tipo de aviso tiene su icono y color.
 *
 * @author Grupo 7 - NRC 36838
 */
class PanelProceso extends JPanel {
    private final DefaultListModel<String[]> modelo = new DefaultListModel<>();
    private final JList<String[]> lista = new JList<>(modelo);
    private final Map<String, Object[]> tipos = new HashMap<>();

    PanelProceso(String titulo) {
        Estilo.tarjeta(this, titulo);
        tipo("ERROR", "✖ ", Estilo.ROJO);
        tipo("REPORTE", "■ ", Estilo.MORADO);
        lista.setFocusable(false);
        lista.setCellRenderer(new DefaultListCellRenderer() {
            @Override
            public Component getListCellRendererComponent(JList<?> l, Object valor, int indice,
                                                          boolean sel, boolean foco) {
                super.getListCellRendererComponent(l, valor, indice, false, false);
                String[] aviso = (String[]) valor;
                Object[] estilo = tipos.getOrDefault(aviso[0], new Object[]{"", Estilo.AZUL_OSCURO});
                boolean ultimo = indice == modelo.size() - 1;
                setBorder(BorderFactory.createEmptyBorder(3, 8, 3, 8));
                setFont(ultimo ? Estilo.FUENTE_NEGRITA : Estilo.FUENTE);
                setBackground(ultimo ? new Color(0xF1, 0xF4, 0xF9) : Color.WHITE);
                setForeground((Color) estilo[1]);
                setText((indice + 1) + ".  " + estilo[0] + aviso[1]);
                return this;
            }
        });
        add(Estilo.scroll(lista, 520, 185), BorderLayout.CENTER);
    }

    final void tipo(String tipo, String prefijo, Color color) {
        tipos.put(tipo, new Object[]{prefijo, color});
    }

    void agregar(String tipo, String mensaje) {
        modelo.addElement(new String[]{tipo, mensaje});
        lista.ensureIndexIsVisible(modelo.size() - 1);
    }
}

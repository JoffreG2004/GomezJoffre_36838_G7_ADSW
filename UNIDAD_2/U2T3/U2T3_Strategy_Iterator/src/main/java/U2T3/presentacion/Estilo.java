package U2T3.presentacion;

import javax.swing.*;
import java.awt.*;

/**
 * CAPA: Presentacion
 * Colores y piezas comunes de la pantalla para que todos los paneles se vean igual.
 *
 * @author Grupo 7 - NRC 36838
 */
final class Estilo {
    static final Color AZUL_OSCURO = new Color(0x1F, 0x3A, 0x5F);
    static final Color AZUL = new Color(0x2F, 0x6F, 0xB3);
    static final Color VERDE = new Color(0x2E, 0x8B, 0x57);
    static final Color ROJO = new Color(0xC0, 0x39, 0x2B);
    static final Color MORADO = new Color(0x7D, 0x3C, 0x98);
    static final Color TURQUESA = new Color(0x13, 0x7C, 0x83);
    static final Color NARANJA = new Color(0xC2, 0x6A, 0x12);
    static final Color GRIS = new Color(0x5F, 0x6B, 0x7A);
    static final Color GRIS_CLARO = new Color(0xB4, 0xBE, 0xCB);
    static final Color FONDO = new Color(0xF2, 0xF4, 0xF7);
    static final Color BORDE = new Color(0xD5, 0xDB, 0xE3);
    static final Font FUENTE = new Font("Segoe UI", Font.PLAIN, 13);
    static final Font FUENTE_NEGRITA = new Font("Segoe UI", Font.BOLD, 13);

    private Estilo() {
    }

    static Color colorResultado(String resultado) {
        if ("Aprobado".equals(resultado)) {
            return VERDE;
        }
        return "No aprobado".equals(resultado) ? ROJO : GRIS;
    }

    static void tarjeta(JPanel panel, String titulo) {
        panel.setLayout(new BorderLayout(0, 6));
        panel.setBackground(Color.WHITE);
        panel.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDE), BorderFactory.createEmptyBorder(8, 10, 8, 10)));
        if (titulo != null) {
            JLabel etiqueta = new JLabel(titulo);
            etiqueta.setFont(new Font("Segoe UI", Font.BOLD, 14));
            etiqueta.setForeground(AZUL_OSCURO);
            panel.add(etiqueta, BorderLayout.NORTH);
        }
    }

    static JScrollPane scroll(JComponent componente, int ancho, int alto) {
        JScrollPane scroll = new JScrollPane(componente);
        scroll.setPreferredSize(new Dimension(ancho, alto));
        scroll.setBorder(BorderFactory.createLineBorder(BORDE));
        scroll.getViewport().setBackground(Color.WHITE);
        return scroll;
    }

    static JButton boton(String texto, Color color) {
        JButton boton = new JButton(texto);
        // Texto siempre blanco y nitido, aunque el boton este bloqueado
        boton.setUI(new javax.swing.plaf.basic.BasicButtonUI() {
            @Override
            protected void paintText(Graphics g, AbstractButton b, Rectangle r, String t) {
                g.setColor(b.getForeground());
                g.drawString(t, r.x, r.y + g.getFontMetrics().getAscent());
            }
        });
        boton.setFont(FUENTE_NEGRITA);
        boton.setForeground(Color.WHITE);
        boton.setBackground(color);
        boton.setBorder(BorderFactory.createEmptyBorder(8, 14, 8, 14));
        boton.setFocusPainted(false);
        boton.setCursor(Cursor.getPredefinedCursor(Cursor.HAND_CURSOR));
        boton.putClientProperty("color", color);
        return boton;
    }

    // Un boton bloqueado se pinta gris claro para que se note
    static void activar(JButton boton, boolean activo) {
        boton.setEnabled(activo);
        boton.setBackground(activo ? (Color) boton.getClientProperty("color") : GRIS_CLARO);
    }

    static JTextField campo(JPanel form, String texto, int columnas) {
        JLabel etiqueta = new JLabel(texto);
        etiqueta.setFont(FUENTE_NEGRITA);
        etiqueta.setForeground(AZUL_OSCURO);
        JTextField campo = new JTextField(columnas);
        campo.setFont(FUENTE);
        campo.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDE), BorderFactory.createEmptyBorder(5, 6, 5, 6)));
        form.add(etiqueta);
        form.add(campo);
        return campo;
    }
}

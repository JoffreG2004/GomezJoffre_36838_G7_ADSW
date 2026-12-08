package U2T3.presentacion;

import javax.swing.*;
import java.awt.*;
import java.awt.geom.Line2D;
import java.awt.geom.Path2D;
import java.awt.geom.RoundRectangle2D;

/**
 * CAPA: Presentacion
 * Dibuja el diagrama de estados del estudiante y resalta el estado actual (patron State).
 * Solo recibe ordenes del mediador.
 *
 * @author Grupo 7 - NRC 36838
 */
class PanelEstados extends JPanel {
    private static final String[] ESTADOS = {"Nuevo", "Aprobado", "No aprobado"};
    private String estudiante = "Ningún estudiante seleccionado";
    private String actual;
    private final Dibujo dibujo = new Dibujo();

    PanelEstados() {
        Estilo.tarjeta(this, "Estados del estudiante (State)");
        dibujo.setPreferredSize(new Dimension(390, 200));
        add(dibujo, BorderLayout.CENTER);
    }

    void mostrar(String nombre, String estado) {
        estudiante = nombre;
        actual = estado;
        dibujo.repaint();
    }

    private class Dibujo extends JComponent {
        @Override
        protected void paintComponent(Graphics g0) {
            Graphics2D g = (Graphics2D) g0.create();
            g.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
            g.setRenderingHint(RenderingHints.KEY_TEXT_ANTIALIASING, RenderingHints.VALUE_TEXT_ANTIALIAS_ON);
            g.setColor(Color.WHITE);
            g.fillRect(0, 0, getWidth(), getHeight());
            g.setFont(Estilo.FUENTE_NEGRITA);
            g.setColor(Estilo.AZUL_OSCURO);
            g.drawString(estudiante, 6, 16);

            // Arriba: Nuevo. Abajo: Aprobado y No aprobado, que cambian entre si al actualizar notas
            int h = 38;
            Rectangle[] cajas = {
                    new Rectangle(135, 32, 120, h),
                    new Rectangle(15, 132, 130, h),
                    new Rectangle(245, 132, 130, h)};
            flecha(g, 165, 70, 95, 132, "≥ 14", 98, 104);
            flecha(g, 225, 70, 295, 132, "< 14", 270, 104);
            flecha(g, 145, 143, 245, 143, "< 14", 182, 137);
            flecha(g, 245, 160, 145, 160, "≥ 14", 182, 176);
            for (int i = 0; i < ESTADOS.length; i++) {
                caja(g, cajas[i], ESTADOS[i]);
            }
            g.setFont(new Font("Segoe UI", Font.ITALIC, 11));
            g.setColor(Estilo.GRIS);
            g.drawString("Abajo: cambia al actualizar las notas", 100, 194);
            g.dispose();
        }

        private void caja(Graphics2D g, Rectangle r, String estado) {
            boolean esActual = estado.equals(actual);
            Color color = "Nuevo".equals(estado) ? Estilo.AZUL : Estilo.colorResultado(estado);
            RoundRectangle2D forma = new RoundRectangle2D.Double(r.x, r.y, r.width, r.height, 14, 14);
            g.setColor(esActual ? color : Color.WHITE);
            g.fill(forma);
            g.setColor(esActual ? color : Estilo.GRIS_CLARO);
            g.setStroke(new BasicStroke(esActual ? 2.5f : 1.3f));
            g.draw(forma);
            g.setFont(esActual ? Estilo.FUENTE_NEGRITA : Estilo.FUENTE);
            g.setColor(esActual ? Color.WHITE : Estilo.GRIS);
            FontMetrics fm = g.getFontMetrics();
            g.drawString(estado, r.x + (r.width - fm.stringWidth(estado)) / 2, r.y + r.height / 2 + 5);
        }

        private void flecha(Graphics2D g, int x1, int y1, int x2, int y2, String etiqueta, int tx, int ty) {
            g.setColor(Estilo.GRIS_CLARO);
            g.setStroke(new BasicStroke(1.6f));
            g.draw(new Line2D.Double(x1, y1, x2, y2));
            double angulo = Math.atan2(y2 - y1, x2 - x1);
            Path2D punta = new Path2D.Double();
            punta.moveTo(x2, y2);
            punta.lineTo(x2 - 9 * Math.cos(angulo - 0.45), y2 - 9 * Math.sin(angulo - 0.45));
            punta.lineTo(x2 - 9 * Math.cos(angulo + 0.45), y2 - 9 * Math.sin(angulo + 0.45));
            punta.closePath();
            g.fill(punta);
            g.setFont(new Font("Segoe UI", Font.PLAIN, 11));
            g.setColor(Estilo.GRIS);
            g.drawString(etiqueta, tx, ty);
        }
    }
}

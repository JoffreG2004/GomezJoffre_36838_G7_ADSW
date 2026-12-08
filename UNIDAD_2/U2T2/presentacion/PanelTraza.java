package U2T2.presentacion;

import javax.swing.*;
import java.awt.*;
import java.util.ArrayDeque;
import java.util.Deque;

/**
 * CAPA: Presentacion
 * Recuadro superior de las pantallas de cada patron. A la izquierda muestra el
 * diagrama animado y a la derecha la lista de pasos de la operacion actual.
 * Los pasos aparecen uno por uno para que se pueda seguir el recorrido.
 *
 * @author Grupo 7 - NRC 36838
 */
class PanelTraza extends JPanel {
    private static final int PAUSA_MS = 700;
    private static final Color AZUL_OSCURO = new Color(0x1F, 0x3A, 0x5F);
    private static final Color GRIS = new Color(0x5F, 0x6B, 0x7A);
    private static final Color VERDE = new Color(0x2E, 0x8B, 0x57);
    private static final Color ROJO = new Color(0xC0, 0x39, 0x2B);
    private static final Color BORDE = new Color(0xD5, 0xDB, 0xE3);

    private enum Tipo { OPERACION, PASO, RESULTADO_OK, RESULTADO_ERROR }

    private static class Linea {
        final Tipo tipo;
        final String elemento;
        final String texto;
        int numero;

        Linea(Tipo tipo, String elemento, String texto) {
            this.tipo = tipo;
            this.elemento = elemento;
            this.texto = texto;
        }
    }

    private final DiagramaPatron diagrama;
    private final DefaultListModel<Linea> lineas = new DefaultListModel<>();
    private final JList<Linea> lista = new JList<>(lineas);
    private final Deque<Linea> enEspera = new ArrayDeque<>();
    private final Timer temporizador = new Timer(PAUSA_MS, e -> mostrarSiguiente());
    private final Color colorPatron;
    private int pasos = 0;

    PanelTraza(String patron, String descripcion, Color colorPatron, DiagramaPatron diagrama) {
        super(new BorderLayout(0, 8));
        this.colorPatron = colorPatron;
        this.diagrama = diagrama;
        setBackground(Color.WHITE);
        setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createMatteBorder(1, 5, 1, 1, colorPatron),
                BorderFactory.createEmptyBorder(10, 12, 10, 12)));

        JLabel titulo = new JLabel("¿Qué está haciendo el patrón " + patron + "?");
        titulo.setFont(new Font("Segoe UI", Font.BOLD, 15));
        titulo.setForeground(colorPatron);
        JLabel detalle = new JLabel(descripcion);
        detalle.setFont(new Font("Segoe UI", Font.ITALIC, 13));
        detalle.setForeground(GRIS);
        JPanel cabecera = new JPanel(new GridLayout(2, 1));
        cabecera.setOpaque(false);
        cabecera.add(titulo);
        cabecera.add(detalle);

        diagrama.setBorder(BorderFactory.createLineBorder(BORDE));
        lista.setCellRenderer(new RenderLinea());
        lista.setFocusable(false);
        JScrollPane scroll = new JScrollPane(lista);
        scroll.setBorder(BorderFactory.createLineBorder(BORDE));
        scroll.setPreferredSize(new Dimension(300, 205));
        scroll.setHorizontalScrollBarPolicy(ScrollPaneConstants.HORIZONTAL_SCROLLBAR_NEVER);

        JPanel centro = new JPanel(new BorderLayout(10, 0));
        centro.setOpaque(false);
        centro.add(diagrama, BorderLayout.CENTER);
        centro.add(scroll, BorderLayout.EAST);

        add(cabecera, BorderLayout.NORTH);
        add(centro, BorderLayout.CENTER);
        nuevaOperacion("Al abrir la pantalla");
    }

    // Cada operacion limpia el recuadro y empieza con su titulo
    void nuevaOperacion(String nombre) {
        encolar(new Linea(Tipo.OPERACION, null, nombre));
    }

    void agregarPaso(String elemento, String texto) {
        encolar(new Linea(Tipo.PASO, elemento, texto));
    }

    void agregarResultado(String texto) {
        boolean error = texto.startsWith("Error") || texto.startsWith("La Edad");
        encolar(new Linea(error ? Tipo.RESULTADO_ERROR : Tipo.RESULTADO_OK, null, "Resultado: " + texto));
    }

    private void encolar(Linea linea) {
        enEspera.add(linea);
        if (!temporizador.isRunning()) {
            temporizador.setInitialDelay(150);
            temporizador.start();
        }
    }

    private void mostrarSiguiente() {
        Linea linea = enEspera.poll();
        if (linea == null) {
            temporizador.stop();
            return;
        }
        if (linea.tipo == Tipo.OPERACION) {
            lineas.clear();
            pasos = 0;
            diagrama.reiniciar();
        } else if (linea.tipo == Tipo.PASO) {
            linea.numero = ++pasos;
            diagrama.activar(linea.elemento);
        }
        lineas.addElement(linea);
        lista.ensureIndexIsVisible(lineas.size() - 1);
        lista.repaint();
    }

    // Cada linea se dibuja con salto de linea automatico; el paso actual va resaltado
    private class RenderLinea extends DefaultListCellRenderer {
        @Override
        public Component getListCellRendererComponent(JList<?> l, Object valor, int indice,
                                                      boolean seleccionada, boolean foco) {
            super.getListCellRendererComponent(l, valor, indice, false, false);
            Linea linea = (Linea) valor;
            boolean ultima = indice == lineas.size() - 1;
            setBorder(BorderFactory.createEmptyBorder(4, 8, 4, 8));
            setBackground(Color.WHITE);
            setFont(new Font("Segoe UI", Font.PLAIN, 12));
            Color color = AZUL_OSCURO;
            String texto = linea.texto;
            boolean negrita = false;
            switch (linea.tipo) {
                case OPERACION:
                    texto = "▶ Operación: " + texto;
                    negrita = true;
                    setBackground(new Color(0xEE, 0xF2, 0xF7));
                    break;
                case PASO:
                    texto = linea.numero + ". " + texto;
                    if (ultima) {
                        negrita = true;
                        color = colorPatron;
                        setBackground(new Color(255 - (255 - colorPatron.getRed()) / 8,
                                255 - (255 - colorPatron.getGreen()) / 8, 255 - (255 - colorPatron.getBlue()) / 8));
                    }
                    break;
                case RESULTADO_OK:
                    texto = "✔ " + texto;
                    negrita = true;
                    color = VERDE;
                    break;
                default:
                    texto = "✖ " + texto;
                    negrita = true;
                    color = ROJO;
                    break;
            }
            setForeground(color);
            String estilo = negrita ? "font-weight:bold;" : "";
            setText("<html><div style='width:215px;" + estilo + "'>" + escapar(texto) + "</div></html>");
            return this;
        }
    }

    private static String escapar(String texto) {
        return texto.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;");
    }
}

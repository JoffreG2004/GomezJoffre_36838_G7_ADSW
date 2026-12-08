package U2T3.presentacion;

import javax.swing.*;
import java.awt.*;

/**
 * CAPA: Presentacion
 * Arma la ventana con la misma distribucion en los tres proyectos:
 * encabezado, formulario, botones, panel del patron con el proceso, y abajo la tabla y el reporte.
 *
 * @author Grupo 7 - NRC 36838
 */
final class Ventana {
    private Ventana() {
    }

    static JTabbedPane pestanas(TablaEstudiantes tabla, PanelReporte reporte) {
        JTabbedPane pestanas = new JTabbedPane();
        pestanas.setFont(Estilo.FUENTE_NEGRITA);
        pestanas.addTab("Estudiantes", tabla);
        pestanas.addTab("Reporte final", reporte);
        return pestanas;
    }

    static JPanel armar(String patrones, JComponent formulario, JComponent botones, JComponent panelPatron,
                        JComponent proceso, JComponent abajo) {
        JPanel encabezado = new JPanel(new GridLayout(2, 1));
        encabezado.setBackground(Estilo.AZUL_OSCURO);
        encabezado.setBorder(BorderFactory.createEmptyBorder(12, 18, 12, 18));
        JLabel titulo = new JLabel("Gestión de Notas");
        titulo.setFont(new Font("Segoe UI", Font.BOLD, 22));
        titulo.setForeground(Color.WHITE);
        JLabel subtitulo = new JLabel("U2T3  |  Patrones " + patrones + "  |  Grupo 7");
        subtitulo.setFont(Estilo.FUENTE);
        subtitulo.setForeground(new Color(0xC9, 0xD6, 0xE8));
        encabezado.add(titulo);
        encabezado.add(subtitulo);

        JPanel arriba = new JPanel(new BorderLayout(0, 10));
        arriba.setOpaque(false);
        arriba.add(formulario, BorderLayout.NORTH);
        arriba.add(botones, BorderLayout.SOUTH);
        JPanel medio = new JPanel(new BorderLayout(12, 0));
        medio.setOpaque(false);
        medio.add(panelPatron, BorderLayout.WEST);
        medio.add(proceso, BorderLayout.CENTER);

        JPanel cuerpo = new JPanel(new BorderLayout(0, 12));
        cuerpo.setOpaque(false);
        cuerpo.setBorder(BorderFactory.createEmptyBorder(12, 16, 14, 16));
        cuerpo.add(arriba, BorderLayout.NORTH);
        cuerpo.add(medio, BorderLayout.CENTER);
        cuerpo.add(abajo, BorderLayout.SOUTH);

        JPanel raiz = new JPanel(new BorderLayout());
        raiz.setBackground(Estilo.FONDO);
        raiz.add(encabezado, BorderLayout.NORTH);
        raiz.add(cuerpo, BorderLayout.CENTER);
        return raiz;
    }

    static JPanel barra(JButton... botones) {
        JPanel barra = new JPanel(new FlowLayout(FlowLayout.LEFT, 8, 0));
        barra.setOpaque(false);
        for (JButton boton : botones) {
            barra.add(boton);
        }
        return barra;
    }
}

package U2T3.presentacion;

import U2T3.logica.ControlEstudiante;
import U2T3.mediador.Componente;
import U2T3.mediador.Mediador;
import U2T3.modelo.Estudiante;
import javax.swing.*;
import javax.swing.table.DefaultTableCellRenderer;
import javax.swing.table.DefaultTableModel;
import java.awt.*;
import java.util.List;

/**
 * CAPA: Presentacion
 * Tabla de estudiantes con el promedio y el resultado.
 * Patron Mediator: Colleague. Al elegir una fila solo avisa al mediador.
 *
 * @author Grupo 7 - NRC 36838
 */
class TablaEstudiantes extends JPanel implements Componente {
    private final DefaultTableModel modelo = new DefaultTableModel(
            new Object[]{"ID", "Apellidos", "Nombres", "Email", "P1", "P2", "P3", "Promedio", "Resultado"}, 0) {
        @Override
        public boolean isCellEditable(int fila, int columna) {
            return false;
        }
    };
    private final JTable tabla = new JTable(modelo);
    private final JLabel lblResumen = new JLabel(" ");
    private boolean refrescando;
    private Mediador mediador;

    TablaEstudiantes() {
        Estilo.tarjeta(this, null);
        tabla.setRowHeight(26);
        tabla.setFont(Estilo.FUENTE);
        tabla.setFillsViewportHeight(true);
        tabla.setShowVerticalLines(true);
        tabla.setGridColor(Estilo.BORDE);
        tabla.setSelectionMode(ListSelectionModel.SINGLE_SELECTION);
        tabla.setSelectionBackground(new Color(0xFD, 0xF0, 0xDC));
        tabla.setSelectionForeground(Color.BLACK);
        tabla.getTableHeader().setReorderingAllowed(false);
        DefaultTableCellRenderer encabezado = new DefaultTableCellRenderer();
        encabezado.setHorizontalAlignment(SwingConstants.CENTER);
        encabezado.setBackground(Estilo.AZUL_OSCURO);
        encabezado.setForeground(Color.WHITE);
        encabezado.setFont(Estilo.FUENTE_NEGRITA);
        DefaultTableCellRenderer centrado = new DefaultTableCellRenderer();
        centrado.setHorizontalAlignment(SwingConstants.CENTER);
        int[] anchos = {75, 120, 110, 190, 50, 50, 50, 70, 100};
        for (int i = 0; i < anchos.length; i++) {
            tabla.getColumnModel().getColumn(i).setHeaderRenderer(encabezado);
            tabla.getColumnModel().getColumn(i).setPreferredWidth(anchos[i]);
            if (i == 0 || i >= 4) {
                tabla.getColumnModel().getColumn(i).setCellRenderer(centrado);
            }
        }
        tabla.getColumnModel().getColumn(8).setCellRenderer(new DefaultTableCellRenderer() {
            @Override
            public Component getTableCellRendererComponent(JTable t, Object valor, boolean sel, boolean foco,
                                                           int fila, int columna) {
                super.getTableCellRendererComponent(t, valor, sel, foco, fila, columna);
                setHorizontalAlignment(SwingConstants.CENTER);
                setFont(Estilo.FUENTE_NEGRITA);
                setForeground(Estilo.colorResultado(String.valueOf(valor)));
                return this;
            }
        });
        tabla.getSelectionModel().addListSelectionListener(e -> {
            if (!e.getValueIsAdjusting() && !refrescando && tabla.getSelectedRow() >= 0) {
                mediador.notificar(this, "SELECCION");
            }
        });
        add(Estilo.scroll(tabla, 840, 150), BorderLayout.CENTER);
        lblResumen.setFont(Estilo.FUENTE_NEGRITA);
        lblResumen.setForeground(Estilo.GRIS);
        add(lblResumen, BorderLayout.SOUTH);
    }

    @Override
    public void setMediador(Mediador mediador) {
        this.mediador = mediador;
    }

    String getSeleccionado() {
        int fila = tabla.getSelectedRow();
        return fila < 0 ? null : String.valueOf(modelo.getValueAt(fila, 0));
    }

    void refrescar(List<Estudiante> lista) {
        refrescando = true;
        modelo.setRowCount(0);
        int aprobados = 0;
        for (Estudiante e : lista) {
            modelo.addRow(new Object[]{e.getId(), e.getApellidos(), e.getNombres(), e.getEmail(),
                    ControlEstudiante.formato(e.getNotaP1()), ControlEstudiante.formato(e.getNotaP2()),
                    ControlEstudiante.formato(e.getNotaP3()), ControlEstudiante.formato(e.getPromedio()),
                    e.getResultado()});
            if ("Aprobado".equals(e.getResultado())) {
                aprobados++;
            }
        }
        lblResumen.setText("Estudiantes: " + lista.size() + "   |   Aprobados: " + aprobados
                + "   |   No aprobados: " + (lista.size() - aprobados) + "   |   Aprueba con promedio de 14 o más");
        refrescando = false;
    }

    // Marca una fila sin avisar la seleccion
    void marcar(String id) {
        refrescando = true;
        tabla.clearSelection();
        for (int i = 0; i < modelo.getRowCount(); i++) {
            if (modelo.getValueAt(i, 0).equals(id)) {
                tabla.setRowSelectionInterval(i, i);
            }
        }
        refrescando = false;
    }
}

package U2T2.presentacion;

import U2T2.fachada.FachadaEstudiante;
import U2T2.modelo.Estudiante;
import U2T2.observador.ObservadorEstudiante;
import U2T2.traza.Traza;

import javax.swing.*;
import javax.swing.table.DefaultTableCellRenderer;
import javax.swing.table.DefaultTableModel;
import java.awt.*;
import java.util.List;

/**
 * CAPA: Presentacion
 * Base de las tres pantallas del CRUD (Bridge, Fachada y Observer).
 * Abajo tiene el formulario, los botones y la tabla de estudiantes, usa
 * FachadaEstudiante para todas las operaciones y arriba muestra con un
 * diagrama lo que hace un solo patron.
 *
 * @author Grupo 7 - NRC 36838
 */
abstract class PantallaPatron extends JFrame implements ObservadorEstudiante {
    private static final Color AZUL_OSCURO = new Color(0x1F, 0x3A, 0x5F);
    private static final Color AZUL = new Color(0x2F, 0x6F, 0xB3);
    private static final Color VERDE = new Color(0x2E, 0x8B, 0x57);
    private static final Color ROJO = new Color(0xC0, 0x39, 0x2B);
    private static final Color GRIS = new Color(0x5F, 0x6B, 0x7A);
    private static final Color FONDO = new Color(0xF2, 0xF4, 0xF7);
    private static final Color BORDE = new Color(0xD5, 0xDB, 0xE3);
    private static final Color FILA_ALTERNA = new Color(0xF7, 0xF9, 0xFC);
    private static final Font FUENTE = new Font("Segoe UI", Font.PLAIN, 14);
    private static final Font FUENTE_NEGRITA = new Font("Segoe UI", Font.BOLD, 14);

    protected final PanelTraza panel;
    private final FachadaEstudiante fachada;
    private final JTextField txtId = new JTextField(10);
    private final JTextField txtNombre = new JTextField(20);
    private final JTextField txtEdad = new JTextField(5);
    private final DefaultTableModel modeloTabla = new DefaultTableModel(new Object[]{"ID", "Nombre", "Edad"}, 0) {
        @Override
        public boolean isCellEditable(int fila, int columna) {
            return false;
        }
    };
    private final JTable tabla = new JTable(modeloTabla);
    private final JLabel lblTotal = new JLabel("Estudiantes registrados: 0");

    protected PantallaPatron(String patron, String descripcion, Color color, DiagramaPatron diagrama) {
        panel = new PanelTraza(patron, descripcion, color, diagrama);
        // La pantalla se conecta a la traza antes de crear la fachada para ver todo desde el inicio
        Traza.conectar((patronMensaje, elemento, mensaje) -> {
            if (patronMensaje.equals(patron)) {
                panel.agregarPaso(elemento, mensaje);
            }
        });
        fachada = new FachadaEstudiante();
        setTitle("CRUD Estudiantes - Patrón " + patron + " (G7)");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        armarVentana(patron);
        pack();
        setLocationRelativeTo(null);
        fachada.suscribir(this);
        actualizarLista();
    }

    // Patron Observer: esta pantalla tambien es observador y se refresca sola
    @Override
    public void actualizar() {
        Traza.registrar(Traza.OBSERVER, "OBSERVADOR",
                getClass().getSimpleName() + " (observador) recibió el aviso y recargó la tabla");
        actualizarLista();
    }

    // La pantalla de Observer usa este gancho para indicar cuando no llego ningun aviso
    protected void despuesDeOperacion() {
    }

    private void armarVentana(String patron) {
        JPanel encabezado = new JPanel(new GridLayout(2, 1));
        encabezado.setBackground(AZUL_OSCURO);
        encabezado.setBorder(BorderFactory.createEmptyBorder(12, 18, 12, 18));
        JLabel lblTitulo = new JLabel("Gestión de Estudiantes");
        lblTitulo.setFont(new Font("Segoe UI", Font.BOLD, 22));
        lblTitulo.setForeground(Color.WHITE);
        JLabel lblSubtitulo = new JLabel("Pantalla del patrón " + patron + "  |  Grupo 7");
        lblSubtitulo.setFont(new Font("Segoe UI", Font.PLAIN, 13));
        lblSubtitulo.setForeground(new Color(0xC9, 0xD6, 0xE8));
        encabezado.add(lblTitulo);
        encabezado.add(lblSubtitulo);

        JPanel form = new JPanel(new GridBagLayout());
        form.setBackground(Color.WHITE);
        form.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDE),
                BorderFactory.createEmptyBorder(10, 14, 10, 14)));
        GridBagConstraints c = new GridBagConstraints();
        c.insets = new Insets(2, 6, 2, 6);
        c.anchor = GridBagConstraints.WEST;
        c.fill = GridBagConstraints.HORIZONTAL;
        agregarCampo(form, c, 0, "ID", txtId, 0.2);
        agregarCampo(form, c, 1, "Nombre", txtNombre, 0.6);
        agregarCampo(form, c, 2, "Edad", txtEdad, 0.2);

        JPanel botones = new JPanel(new FlowLayout(FlowLayout.LEFT, 8, 0));
        botones.setOpaque(false);
        JButton btnAgregar = crearBoton("Agregar", VERDE);
        JButton btnActualizar = crearBoton("Actualizar", AZUL);
        JButton btnEliminar = crearBoton("Eliminar", ROJO);
        JButton btnListar = crearBoton("Listar Todos", GRIS);
        botones.add(btnAgregar);
        botones.add(btnActualizar);
        botones.add(btnEliminar);
        botones.add(btnListar);

        configurarTabla();
        JScrollPane scroll = new JScrollPane(tabla);
        scroll.setPreferredSize(new Dimension(600, 110));
        scroll.setBorder(BorderFactory.createLineBorder(BORDE));
        scroll.getViewport().setBackground(Color.WHITE);
        JLabel lblLista = new JLabel("Lista de estudiantes");
        lblLista.setFont(new Font("Segoe UI", Font.BOLD, 15));
        lblLista.setForeground(AZUL_OSCURO);
        lblTotal.setFont(FUENTE);
        lblTotal.setForeground(GRIS);
        JPanel panelLista = new JPanel(new BorderLayout(4, 4));
        panelLista.setOpaque(false);
        panelLista.add(lblLista, BorderLayout.NORTH);
        panelLista.add(scroll, BorderLayout.CENTER);
        panelLista.add(lblTotal, BorderLayout.SOUTH);

        // Abajo: formulario, botones y tabla
        JPanel formYBotones = new JPanel(new BorderLayout(0, 10));
        formYBotones.setOpaque(false);
        formYBotones.add(form, BorderLayout.NORTH);
        formYBotones.add(botones, BorderLayout.SOUTH);
        JPanel abajo = new JPanel(new BorderLayout(0, 10));
        abajo.setOpaque(false);
        abajo.add(formYBotones, BorderLayout.NORTH);
        abajo.add(panelLista, BorderLayout.CENTER);

        // Arriba: el recuadro del patron
        JPanel cuerpo = new JPanel(new BorderLayout(0, 12));
        cuerpo.setOpaque(false);
        cuerpo.setBorder(BorderFactory.createEmptyBorder(12, 16, 14, 16));
        cuerpo.add(panel, BorderLayout.NORTH);
        cuerpo.add(abajo, BorderLayout.CENTER);

        JPanel raiz = new JPanel(new BorderLayout());
        raiz.setBackground(FONDO);
        raiz.add(encabezado, BorderLayout.NORTH);
        raiz.add(cuerpo, BorderLayout.CENTER);
        setContentPane(raiz);

        btnAgregar.addActionListener(e -> ejecutar("Agregar"));
        btnActualizar.addActionListener(e -> ejecutar("Actualizar"));
        btnEliminar.addActionListener(e -> ejecutar("Eliminar"));
        btnListar.addActionListener(e -> ejecutar("Listar Todos"));
    }

    // Cada boton abre una operacion nueva en el recuadro y pide el trabajo a la fachada
    private void ejecutar(String operacion) {
        panel.nuevaOperacion(operacion);
        String resultado = null;
        try {
            switch (operacion) {
                case "Agregar":
                    resultado = fachada.agregarEstudiante(txtId.getText(), txtNombre.getText(), leerEdad());
                    break;
                case "Actualizar":
                    resultado = fachada.actualizarEstudiante(txtId.getText(), txtNombre.getText(), leerEdad());
                    break;
                case "Eliminar":
                    resultado = fachada.eliminarEstudiante(txtId.getText());
                    break;
                default:
                    actualizarLista();
                    break;
            }
        } catch (NumberFormatException ex) {
            resultado = "La Edad debe ser un numero entero.";
        }
        despuesDeOperacion();
        if (resultado != null) {
            panel.agregarResultado(resultado);
        }
    }

    private int leerEdad() {
        return Integer.parseInt(txtEdad.getText().trim());
    }

    private void actualizarLista() {
        List<Estudiante> lista = fachada.listarTodos();
        modeloTabla.setRowCount(0);
        for (Estudiante estudiante : lista) {
            modeloTabla.addRow(new Object[]{estudiante.getId(), estudiante.getNombre(), estudiante.getEdad()});
        }
        lblTotal.setText("Estudiantes registrados: " + lista.size());
    }

    private void agregarCampo(JPanel form, GridBagConstraints c, int columna, String texto,
                              JTextField campo, double peso) {
        JLabel etiqueta = new JLabel(texto);
        etiqueta.setFont(FUENTE_NEGRITA);
        etiqueta.setForeground(AZUL_OSCURO);
        c.gridx = columna;
        c.gridy = 0;
        c.weightx = peso;
        form.add(etiqueta, c);
        campo.setFont(FUENTE);
        campo.setBorder(BorderFactory.createCompoundBorder(
                BorderFactory.createLineBorder(BORDE),
                BorderFactory.createEmptyBorder(6, 8, 6, 8)));
        c.gridy = 1;
        form.add(campo, c);
    }

    private JButton crearBoton(String texto, Color color) {
        JButton boton = new JButton(texto);
        boton.setUI(new javax.swing.plaf.basic.BasicButtonUI());
        boton.setFont(FUENTE_NEGRITA);
        boton.setForeground(Color.WHITE);
        boton.setBackground(color);
        boton.setFocusPainted(false);
        boton.setBorder(BorderFactory.createEmptyBorder(9, 18, 9, 18));
        boton.setCursor(Cursor.getPredefinedCursor(Cursor.HAND_CURSOR));
        boton.addMouseListener(new java.awt.event.MouseAdapter() {
            @Override
            public void mouseEntered(java.awt.event.MouseEvent e) {
                boton.setBackground(color.darker());
            }

            @Override
            public void mouseExited(java.awt.event.MouseEvent e) {
                boton.setBackground(color);
            }
        });
        return boton;
    }

    private void configurarTabla() {
        tabla.setRowHeight(26);
        tabla.setFont(FUENTE);
        tabla.setFillsViewportHeight(true);
        tabla.setSelectionMode(ListSelectionModel.SINGLE_SELECTION);
        tabla.setShowVerticalLines(true);
        tabla.setGridColor(BORDE);
        tabla.setIntercellSpacing(new Dimension(1, 1));
        tabla.setSelectionBackground(new Color(0xD6, 0xE6, 0xF7));
        tabla.setSelectionForeground(Color.BLACK);
        tabla.getTableHeader().setReorderingAllowed(false);
        tabla.getTableHeader().setPreferredSize(new Dimension(0, 30));

        DefaultTableCellRenderer encabezado = new DefaultTableCellRenderer() {
            @Override
            public Component getTableCellRendererComponent(JTable t, Object v, boolean sel,
                                                           boolean foco, int fila, int columna) {
                super.getTableCellRendererComponent(t, v, sel, foco, fila, columna);
                int derecha = columna < t.getColumnCount() - 1 ? 1 : 0;
                setBorder(BorderFactory.createMatteBorder(0, 0, 0, derecha, new Color(0x6F, 0x8C, 0xB0)));
                return this;
            }
        };
        encabezado.setHorizontalAlignment(SwingConstants.CENTER);
        encabezado.setBackground(AZUL_OSCURO);
        encabezado.setForeground(Color.WHITE);
        encabezado.setFont(FUENTE_NEGRITA);
        for (int i = 0; i < tabla.getColumnCount(); i++) {
            tabla.getColumnModel().getColumn(i).setHeaderRenderer(encabezado);
        }
        DefaultTableCellRenderer centrado = new FilaRenderer(SwingConstants.CENTER);
        DefaultTableCellRenderer izquierda = new FilaRenderer(SwingConstants.LEFT);
        tabla.getColumnModel().getColumn(0).setCellRenderer(centrado);
        tabla.getColumnModel().getColumn(1).setCellRenderer(izquierda);
        tabla.getColumnModel().getColumn(2).setCellRenderer(centrado);
        tabla.getColumnModel().getColumn(0).setPreferredWidth(120);
        tabla.getColumnModel().getColumn(1).setPreferredWidth(360);
        tabla.getColumnModel().getColumn(2).setPreferredWidth(70);

        // Al seleccionar una fila se llenan los campos para actualizar o eliminar
        tabla.getSelectionModel().addListSelectionListener(e -> {
            int fila = tabla.getSelectedRow();
            if (!e.getValueIsAdjusting() && fila >= 0) {
                txtId.setText(String.valueOf(modeloTabla.getValueAt(fila, 0)));
                txtNombre.setText(String.valueOf(modeloTabla.getValueAt(fila, 1)));
                txtEdad.setText(String.valueOf(modeloTabla.getValueAt(fila, 2)));
            }
        });
    }

    // Filas alternadas para leer mejor la lista
    private static class FilaRenderer extends DefaultTableCellRenderer {
        FilaRenderer(int alineacion) {
            setHorizontalAlignment(alineacion);
        }

        @Override
        public Component getTableCellRendererComponent(JTable tabla, Object valor, boolean seleccionada,
                                                       boolean foco, int fila, int columna) {
            super.getTableCellRendererComponent(tabla, valor, seleccionada, false, fila, columna);
            setBorder(BorderFactory.createEmptyBorder(0, 10, 0, 10));
            if (!seleccionada) {
                setBackground(fila % 2 == 0 ? Color.WHITE : FILA_ALTERNA);
            }
            return this;
        }
    }
}

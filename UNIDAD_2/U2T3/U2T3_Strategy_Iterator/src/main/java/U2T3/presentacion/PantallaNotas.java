package U2T3.presentacion;

import U2T3.estrategia.EstrategiaReporte;
import U2T3.estrategia.ReporteAprobados;
import U2T3.estrategia.ReporteGeneral;
import U2T3.estrategia.ReporteNoAprobados;
import U2T3.iterador.IteradorEstudiante;
import U2T3.logica.ControlEstudiante;
import U2T3.modelo.Estudiante;

import javax.swing.*;
import java.awt.*;
import java.util.ArrayList;
import java.util.List;

/**
 * CAPA: Presentacion
 * Pantalla del CRUD de notas. Se elige la estrategia: General, Aprobados o No aprobados
 * (patron Strategy). El boton Listar recorre paso a paso al grupo de esa estrategia con un
 * iterador (patron Iterator) y al final la estrategia calcula el resumen del grupo.
 * Generar reporte usa la misma estrategia.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PantallaNotas extends JFrame {
    private static final int PAUSA_MS = 700;

    private final ControlEstudiante control = new ControlEstudiante();
    private final EstrategiaReporte[] estrategias = {new ReporteGeneral(), new ReporteAprobados(),
            new ReporteNoAprobados()};

    private final FormularioEstudiante formulario = new FormularioEstudiante();
    private final TablaEstudiantes tabla = new TablaEstudiantes(this::seleccionar);
    private final PanelReporte reporte = new PanelReporte();
    private final PanelProceso proceso = new PanelProceso("¿Qué se está haciendo? (Strategy e Iterator)");
    private final JTabbedPane pestanas = Ventana.pestanas(tabla, reporte);
    private final JComboBox<String> cmbEstrategia = new JComboBox<>();
    private final JLabel lblCalculo = new JLabel(" ");
    private final DefaultListModel<String> modeloRecorrido = new DefaultListModel<>();
    private final JList<String> listaRecorrido = new JList<>(modeloRecorrido);
    private final Timer recorrido = new Timer(PAUSA_MS, e -> pasoRecorrido());
    private IteradorEstudiante iterador;
    private final List<Estudiante> visitados = new ArrayList<>();

    public PantallaNotas() {
        setTitle("U2T3 - Notas con Strategy e Iterator (G7)");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        proceso.tipo("ESTRATEGIA", "◆ ", Estilo.NARANJA);
        proceso.tipo("ITERADOR", "▶ ", Estilo.AZUL);
        proceso.tipo("RESULTADO", "✔ ", Estilo.VERDE);

        JButton btnAgregar = Estilo.boton("Agregar", Estilo.VERDE);
        JButton btnActualizar = Estilo.boton("Actualizar", Estilo.AZUL);
        JButton btnEliminar = Estilo.boton("Eliminar", Estilo.ROJO);
        JButton btnListar = Estilo.boton("Listar", Estilo.TURQUESA);
        JButton btnReporte = Estilo.boton("Generar reporte", Estilo.MORADO);
        JButton btnLimpiar = Estilo.boton("Limpiar", Estilo.GRIS);
        btnAgregar.addActionListener(e -> guardar(true));
        btnActualizar.addActionListener(e -> guardar(false));
        btnEliminar.addActionListener(e -> eliminar());
        btnListar.addActionListener(e -> iniciarRecorrido());
        btnReporte.addActionListener(e -> generarReporte());
        btnLimpiar.addActionListener(e -> formulario.limpiar());

        for (EstrategiaReporte estrategia : estrategias) {
            cmbEstrategia.addItem(estrategia.getNombre() + " (" + estrategia.getRegla() + ")");
        }
        cmbEstrategia.addActionListener(e -> cambiarEstrategia());
        setContentPane(Ventana.armar("Strategy e Iterator", formulario,
                Ventana.barra(btnAgregar, btnActualizar, btnEliminar, btnListar, btnReporte, btnLimpiar),
                panelRecorrido(), proceso, pestanas));
        tabla.refrescar(control.listarTodos());
        pack();
        setLocationRelativeTo(null);
    }

    // ---------- CRUD
    private void guardar(boolean nuevo) {
        double[] notas = formulario.getNotas();
        String resultado = nuevo
                ? control.agregar(formulario.getId(), formulario.getApellidos(), formulario.getNombres(),
                formulario.getEmail(), notas[0], notas[1], notas[2])
                : control.actualizar(formulario.getId(), formulario.getApellidos(), formulario.getNombres(),
                formulario.getEmail(), notas[0], notas[1], notas[2]);
        terminarAccion(resultado);
    }

    private void eliminar() {
        terminarAccion(control.eliminar(formulario.getId()));
    }

    private void terminarAccion(String resultado) {
        boolean error = resultado.startsWith("Error");
        proceso.agregar(error ? "ERROR" : "RESULTADO", resultado);
        if (!error) {
            formulario.limpiar();
        }
        tabla.refrescar(control.listarTodos());
        pestanas.setSelectedIndex(0);
    }

    // Patron Strategy: se cambia la estrategia del contexto sin tocar el resto del codigo
    private void cambiarEstrategia() {
        EstrategiaReporte elegida = estrategias[cmbEstrategia.getSelectedIndex()];
        control.setEstrategia(elegida);
        proceso.agregar("ESTRATEGIA", "Estrategia cambiada a: " + elegida.getNombre() + " (" + elegida.getRegla() + ")");
        lblCalculo.setText(" ");
    }

    // Patron Iterator: se pide un iterador del grupo y se recorre un estudiante por paso
    private void iniciarRecorrido() {
        if (recorrido.isRunning()) {
            return;
        }
        iterador = control.crearIteradorDelGrupo();
        visitados.clear();
        modeloRecorrido.clear();
        lblCalculo.setText(" ");
        proceso.agregar("ITERADOR", "Se crea el iterador del grupo " + control.getEstrategia().getNombre());
        pestanas.setSelectedIndex(0);
        recorrido.start();
    }

    private void pasoRecorrido() {
        if (!iterador.tieneSiguiente()) {
            recorrido.stop();
            proceso.agregar("ITERADOR", "Recorrido terminado: " + visitados.size() + " estudiantes visitados");
            // Patron Strategy: la estrategia elegida calcula el resumen de su grupo
            String calculo = control.calcularGrupo();
            proceso.agregar("ESTRATEGIA", calculo);
            lblCalculo.setText(calculo);
            listaRecorrido.repaint();
            return;
        }
        Estudiante actual = iterador.siguiente();
        visitados.add(actual);
        modeloRecorrido.addElement(visitados.size() + ". " + actual.getNombreCompleto() + "  "
                + ControlEstudiante.formato(actual.getPromedio()) + "  " + actual.getResultado());
        listaRecorrido.ensureIndexIsVisible(modeloRecorrido.size() - 1);
        proceso.agregar("ITERADOR", "Visita " + visitados.size() + ": " + actual.getNombreCompleto()
                + ", promedio " + ControlEstudiante.formato(actual.getPromedio()) + " (" + actual.getResultado() + ")");
        tabla.refrescar(visitados);
    }

    private void generarReporte() {
        reporte.mostrar(control.generarReporte());
        proceso.agregar("REPORTE", "Reporte generado con la estrategia " + control.getEstrategia().getNombre());
        lblCalculo.setText(control.calcularGrupo());
        pestanas.setSelectedIndex(1);
    }

    private void seleccionar(String id) {
        control.buscar(id).ifPresent(formulario::mostrar);
    }

    // ---------- panel del patron: estrategia, recorrido y calculo
    private JPanel panelRecorrido() {
        JPanel panel = new JPanel();
        Estilo.tarjeta(panel, "Recorrido del iterador (Iterator)");
        JPanel opciones = new JPanel(new BorderLayout(0, 4));
        opciones.setOpaque(false);
        opciones.add(etiqueta("Estrategia de reporte (Strategy)", Estilo.NARANJA), BorderLayout.NORTH);
        opciones.add(cmbEstrategia, BorderLayout.CENTER);
        cmbEstrategia.setFont(Estilo.FUENTE);
        lblCalculo.setFont(Estilo.FUENTE_NEGRITA);
        lblCalculo.setForeground(Estilo.NARANJA);
        listaRecorrido.setFocusable(false);
        listaRecorrido.setCellRenderer(new DefaultListCellRenderer() {
            @Override
            public Component getListCellRendererComponent(JList<?> l, Object valor, int indice,
                                                          boolean sel, boolean foco) {
                super.getListCellRendererComponent(l, valor, indice, false, false);
                boolean actual = indice == modeloRecorrido.size() - 1 && recorrido.isRunning();
                setBorder(BorderFactory.createEmptyBorder(3, 6, 3, 6));
                setFont(actual ? Estilo.FUENTE_NEGRITA : Estilo.FUENTE);
                setForeground(actual ? Estilo.AZUL : Estilo.VERDE);
                setText((actual ? "▶  " : "✔  ") + valor + (actual ? "   (iterador aquí)" : ""));
                return this;
            }
        });
        JPanel centro = new JPanel(new BorderLayout(0, 8));
        centro.setOpaque(false);
        centro.add(opciones, BorderLayout.NORTH);
        centro.add(Estilo.scroll(listaRecorrido, 400, 100), BorderLayout.CENTER);
        centro.add(lblCalculo, BorderLayout.SOUTH);
        panel.add(centro, BorderLayout.CENTER);
        return panel;
    }

    private JLabel etiqueta(String texto, Color color) {
        JLabel etiqueta = new JLabel(texto);
        etiqueta.setFont(Estilo.FUENTE_NEGRITA);
        etiqueta.setForeground(color);
        return etiqueta;
    }

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> new PantallaNotas().setVisible(true));
    }
}

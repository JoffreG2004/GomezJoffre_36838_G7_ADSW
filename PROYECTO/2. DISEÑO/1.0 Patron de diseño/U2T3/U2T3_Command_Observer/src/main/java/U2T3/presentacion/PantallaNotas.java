package U2T3.presentacion;

import U2T3.comando.ActualizarEstudianteComando;
import U2T3.comando.AgregarEstudianteComando;
import U2T3.comando.Comando;
import U2T3.comando.EliminarEstudianteComando;
import U2T3.comando.GenerarReporteComando;
import U2T3.comando.InvocadorComandos;
import U2T3.comando.ListarEstudiantesComando;
import U2T3.logica.ControlEstudiante;
import U2T3.observador.ObservadorConsola;
import U2T3.observador.ObservadorProceso;

import javax.swing.*;
import java.awt.*;

/**
 * CAPA: Presentacion
 * Pantalla del CRUD de notas. Cada boton crea un comando y lo pone en la cola del
 * invocador (patron Command). La pantalla esta suscrita al invocador y muestra en vivo
 * cada aviso: la cola, lo que se esta ejecutando, los resultados y el reporte (patron Observer).
 *
 * @author Grupo 7 - NRC 36838
 */
public class PantallaNotas extends JFrame implements ObservadorProceso {
    private static final int PAUSA_MS = 700;

    private final ControlEstudiante control = new ControlEstudiante();
    private final InvocadorComandos invocador = new InvocadorComandos();

    private final FormularioEstudiante formulario = new FormularioEstudiante();
    private final TablaEstudiantes tabla = new TablaEstudiantes(this::seleccionar);
    private final PanelReporte reporte = new PanelReporte();
    private final PanelProceso proceso = new PanelProceso("¿Qué se está haciendo? (Observer)");
    private final DefaultListModel<String> modeloCola = new DefaultListModel<>();
    private final JLabel lblEjecutados = new JLabel("Comandos ejecutados: 0");
    private final JTabbedPane pestanas = Ventana.pestanas(tabla, reporte);
    private final Timer ejecucion = new Timer(PAUSA_MS, e -> ejecutarPaso());

    public PantallaNotas() {
        setTitle("U2T3 - Notas con Command y Observer (G7)");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        // Patron Observer: la pantalla y la consola se suscriben al invocador
        invocador.agregarObservador(this);
        invocador.agregarObservador(new ObservadorConsola());
        proceso.tipo("EN_COLA", "+ ", Estilo.GRIS);
        proceso.tipo("EJECUTANDO", "▶ ", Estilo.AZUL);
        proceso.tipo("RESULTADO", "✔ ", Estilo.VERDE);

        JButton btnAgregar = Estilo.boton("Agregar", Estilo.VERDE);
        JButton btnActualizar = Estilo.boton("Actualizar", Estilo.AZUL);
        JButton btnEliminar = Estilo.boton("Eliminar", Estilo.ROJO);
        JButton btnListar = Estilo.boton("Listar", Estilo.TURQUESA);
        JButton btnReporte = Estilo.boton("Generar reporte", Estilo.MORADO);
        JButton btnLimpiar = Estilo.boton("Limpiar", Estilo.GRIS);
        btnAgregar.addActionListener(e -> encolar(new AgregarEstudianteComando(control, formulario.getId(),
                formulario.getApellidos(), formulario.getNombres(), formulario.getEmail(),
                formulario.getNotas()[0], formulario.getNotas()[1], formulario.getNotas()[2])));
        btnActualizar.addActionListener(e -> encolar(new ActualizarEstudianteComando(control, formulario.getId(),
                formulario.getApellidos(), formulario.getNombres(), formulario.getEmail(),
                formulario.getNotas()[0], formulario.getNotas()[1], formulario.getNotas()[2])));
        btnEliminar.addActionListener(e -> encolar(new EliminarEstudianteComando(control, formulario.getId())));
        btnListar.addActionListener(e -> encolar(new ListarEstudiantesComando(control)));
        btnReporte.addActionListener(e -> encolar(new GenerarReporteComando(control)));
        btnLimpiar.addActionListener(e -> formulario.limpiar());

        JList<String> listaCola = new JList<>(modeloCola);
        listaCola.setFont(Estilo.FUENTE);
        listaCola.setForeground(Estilo.AZUL_OSCURO);
        listaCola.setFocusable(false);
        JPanel cola = new JPanel();
        Estilo.tarjeta(cola, "Cola de comandos (Command)");
        cola.add(Estilo.scroll(listaCola, 300, 160), BorderLayout.CENTER);
        lblEjecutados.setFont(Estilo.FUENTE_NEGRITA);
        lblEjecutados.setForeground(Estilo.GRIS);
        cola.add(lblEjecutados, BorderLayout.SOUTH);

        setContentPane(Ventana.armar("Command y Observer", formulario,
                Ventana.barra(btnAgregar, btnActualizar, btnEliminar, btnListar, btnReporte, btnLimpiar),
                cola, proceso, pestanas));
        tabla.refrescar(control.listarTodos());
        pack();
        setLocationRelativeTo(null);
    }

    // Patron Observer: cada aviso del invocador llega aqui
    @Override
    public void actualizar(String tipo, String mensaje) {
        if ("REPORTE".equals(tipo)) {
            reporte.mostrar(mensaje);
            pestanas.setSelectedIndex(1);
            mensaje = "Reporte generado (ver pestaña Reporte final)";
        } else if ("RESULTADO".equals(tipo)) {
            pestanas.setSelectedIndex(0);
        }
        proceso.agregar(tipo, mensaje);
        modeloCola.clear();
        for (String descripcion : invocador.getPendientes()) {
            modeloCola.addElement(descripcion);
        }
        lblEjecutados.setText("Comandos ejecutados: " + invocador.getHistorial().size());
        tabla.refrescar(control.listarTodos());
    }

    // Los botones solo crean el comando y lo ponen en la cola
    private void encolar(Comando comando) {
        invocador.agregarComando(comando);
        if (!(comando instanceof ListarEstudiantesComando || comando instanceof GenerarReporteComando)) {
            formulario.limpiar();
        }
        if (!ejecucion.isRunning()) {
            ejecucion.start();
        }
    }

    // Ejecuta un comando cada cierto tiempo para que se vea el avance
    private void ejecutarPaso() {
        if (!invocador.ejecutarSiguiente()) {
            ejecucion.stop();
        }
    }

    private void seleccionar(String id) {
        control.buscar(id).ifPresent(formulario::mostrar);
    }

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> new PantallaNotas().setVisible(true));
    }
}

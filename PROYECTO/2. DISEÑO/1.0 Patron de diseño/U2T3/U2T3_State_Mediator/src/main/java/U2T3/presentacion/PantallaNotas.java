package U2T3.presentacion;

import U2T3.logica.ControlEstudiante;
import javax.swing.*;

/**
 * CAPA: Presentacion
 * Pantalla del CRUD de notas. Solo crea los paneles y el mediador que los coordina (patron Mediator).
 * El diagrama muestra en que estado esta cada estudiante (patron State).
 *
 * @author Grupo 7 - NRC 36838
 */
public class PantallaNotas extends JFrame {

    public PantallaNotas() {
        setTitle("U2T3 - Notas con State y Mediator (G7)");
        setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE);
        FormularioEstudiante formulario = new FormularioEstudiante();
        PanelAcciones acciones = new PanelAcciones();
        TablaEstudiantes tabla = new TablaEstudiantes();
        PanelEstados estados = new PanelEstados();
        PanelProceso proceso = new PanelProceso("¿Qué se está haciendo? (Mediator)");
        proceso.tipo("MEDIADOR", "◆ ", Estilo.AZUL);
        proceso.tipo("ESTADO", "● ", Estilo.NARANJA);
        proceso.tipo("RESULTADO", "✔ ", Estilo.VERDE);
        PanelReporte reporte = new PanelReporte();
        JTabbedPane pestanas = Ventana.pestanas(tabla, reporte);
        new MediadorNotas(new ControlEstudiante(), formulario, acciones, tabla, estados, proceso, reporte, pestanas);
        setContentPane(Ventana.armar("State y Mediator", formulario, acciones, estados, proceso, pestanas));
        pack();
        setLocationRelativeTo(null);
    }

    public static void main(String[] args) {
        SwingUtilities.invokeLater(() -> new PantallaNotas().setVisible(true));
    }
}

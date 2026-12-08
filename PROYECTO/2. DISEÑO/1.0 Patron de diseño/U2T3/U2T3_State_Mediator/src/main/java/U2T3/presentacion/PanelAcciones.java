package U2T3.presentacion;

import U2T3.mediador.Componente;
import U2T3.mediador.Mediador;
import javax.swing.*;
import java.awt.*;

/**
 * CAPA: Presentacion
 * Patron Mediator: Colleague. Botones del CRUD. Cada boton solo avisa al mediador que fue presionado.
 *
 * @author Grupo 7 - NRC 36838
 */
class PanelAcciones extends JPanel implements Componente {
    private final JButton btnAgregar = Estilo.boton("Agregar", Estilo.VERDE);
    private final JButton btnActualizar = Estilo.boton("Actualizar", Estilo.AZUL);
    private final JButton btnEliminar = Estilo.boton("Eliminar", Estilo.ROJO);
    private final JButton btnListar = Estilo.boton("Listar", Estilo.TURQUESA);
    private final JButton btnReporte = Estilo.boton("Generar reporte", Estilo.MORADO);
    private final JButton btnLimpiar = Estilo.boton("Limpiar", Estilo.GRIS);
    private final JButton[] todos = {btnAgregar, btnActualizar, btnEliminar, btnListar, btnReporte, btnLimpiar};
    private Mediador mediador;

    PanelAcciones() {
        super(new FlowLayout(FlowLayout.LEFT, 8, 0));
        setOpaque(false);
        String[] eventos = {"AGREGAR", "ACTUALIZAR", "ELIMINAR", "LISTAR", "REPORTE", "LIMPIAR"};
        for (int i = 0; i < todos.length; i++) {
            String evento = eventos[i];
            todos[i].addActionListener(e -> mediador.notificar(this, evento));
            add(todos[i]);
        }
    }

    @Override
    public void setMediador(Mediador mediador) {
        this.mediador = mediador;
    }

    // Actualizar y Eliminar solo se usan con un estudiante seleccionado
    void permitirSeleccion(boolean activo) {
        Estilo.activar(btnActualizar, activo);
        Estilo.activar(btnEliminar, activo);
    }

    void permitirTodo(boolean activo) {
        for (JButton boton : todos) {
            Estilo.activar(boton, activo);
        }
    }
}

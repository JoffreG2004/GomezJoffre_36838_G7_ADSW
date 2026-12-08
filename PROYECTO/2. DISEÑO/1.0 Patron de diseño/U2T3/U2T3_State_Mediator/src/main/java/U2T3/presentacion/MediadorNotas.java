package U2T3.presentacion;

import U2T3.logica.ControlEstudiante;
import U2T3.mediador.Componente;
import U2T3.mediador.Mediador;
import U2T3.modelo.Estudiante;

import javax.swing.*;
import java.util.ArrayDeque;
import java.util.Deque;
import java.util.Optional;

/**
 * CAPA: Presentacion
 * Patron Mediator: Concrete Mediator.
 * Recibe los avisos de los botones y de la tabla, y decide que hace cada panel:
 * llama a la logica, actualiza la tabla, el diagrama de estados, el formulario,
 * el registro del proceso y el reporte. Los paneles no se conocen entre ellos.
 * Cada accion se hace en pasos de 700 ms para que se vea lo que esta pasando.
 *
 * @author Grupo 7 - NRC 36838
 */
class MediadorNotas implements Mediador {
    private static final int PAUSA_MS = 700;

    private final ControlEstudiante control;
    private final FormularioEstudiante formulario;
    private final PanelAcciones acciones;
    private final TablaEstudiantes tabla;
    private final PanelEstados estados;
    private final PanelProceso proceso;
    private final PanelReporte reporte;
    private final JTabbedPane pestanas;
    private final Deque<Runnable> pasos = new ArrayDeque<>();
    private final Timer temporizador = new Timer(PAUSA_MS, e -> siguientePaso());

    MediadorNotas(ControlEstudiante control, FormularioEstudiante formulario, PanelAcciones acciones,
                  TablaEstudiantes tabla, PanelEstados estados, PanelProceso proceso, PanelReporte reporte,
                  JTabbedPane pestanas) {
        this.control = control;
        this.formulario = formulario;
        this.acciones = acciones;
        this.tabla = tabla;
        this.estados = estados;
        this.proceso = proceso;
        this.reporte = reporte;
        this.pestanas = pestanas;
        for (Componente componente : new Componente[]{acciones, tabla}) {
            componente.setMediador(this);
        }
        acciones.permitirSeleccion(false);
        tabla.refrescar(control.listarTodos());
    }

    @Override
    public void notificar(Componente emisor, String evento) {
        if (temporizador.isRunning()) {
            return;
        }
        switch (evento) {
            case "AGREGAR":
                agregar();
                break;
            case "ACTUALIZAR":
                actualizar();
                break;
            case "ELIMINAR":
                eliminar();
                break;
            case "LISTAR":
                proceso.agregar("MEDIADOR", "Acciones avisa: Listar");
                pasos.add(() -> {
                    tabla.refrescar(control.listarTodos());
                    pestanas.setSelectedIndex(0);
                    proceso.agregar("RESULTADO", control.listar());
                });
                iniciarPasos();
                break;
            case "REPORTE":
                reporte.mostrar(control.generarReporte());
                pestanas.setSelectedIndex(1);
                proceso.agregar("REPORTE", "Reporte generado (ver pestaña Reporte final)");
                break;
            case "LIMPIAR":
                limpiar();
                break;
            case "SELECCION":
                seleccionar(tabla.getSeleccionado());
                break;
            default:
                break;
        }
    }

    // ---------- acciones que coordina el mediador
    private void agregar() {
        String id = formulario.getId();
        double[] notas = formulario.getNotas();
        proceso.agregar("MEDIADOR", "Acciones avisa: Agregar");
        pasos.add(() -> {
            String resultado = control.agregar(id, formulario.getApellidos(), formulario.getNombres(),
                    formulario.getEmail(), notas[0], notas[1], notas[2]);
            if (resultado.startsWith("Error")) {
                proceso.agregar("ERROR", resultado);
                pasos.clear();
                return;
            }
            Estudiante nuevo = control.buscar(id).get();
            estados.mostrar(nuevo.getNombreCompleto() + " (" + nuevo.getId() + ")", "Nuevo");
            proceso.agregar("ESTADO", nuevo.getNombreCompleto() + " se crea en estado Nuevo");
            pasos.add(() -> terminar(nuevo, resultado));
        });
        iniciarPasos();
    }

    private void actualizar() {
        String id = tabla.getSeleccionado();
        double[] notas = formulario.getNotas();
        proceso.agregar("MEDIADOR", "Acciones avisa: Actualizar");
        pasos.add(() -> {
            String resultado = control.actualizar(id, formulario.getApellidos(), formulario.getNombres(),
                    formulario.getEmail(), notas[0], notas[1], notas[2]);
            if (resultado.startsWith("Error")) {
                proceso.agregar("ERROR", resultado);
                return;
            }
            terminar(control.buscar(id).get(), resultado);
        });
        iniciarPasos();
    }

    private void eliminar() {
        String id = tabla.getSeleccionado();
        proceso.agregar("MEDIADOR", "Acciones avisa: Eliminar el estudiante con ID " + id);
        pasos.add(() -> {
            proceso.agregar("RESULTADO", control.eliminar(id));
            limpiar();
        });
        iniciarPasos();
    }

    // Muestra el estado final y deja la pantalla lista para otro registro
    private void terminar(Estudiante estudiante, String resultado) {
        estados.mostrar(estudiante.getNombreCompleto() + " (" + estudiante.getId() + ")",
                estudiante.getEstado().getNombre());
        // resultado: "Agregado: Nombre, promedio X, pasa de A a B". Se muestra en dos lineas
        int corte = resultado.lastIndexOf(", ");
        proceso.agregar("RESULTADO", resultado.substring(0, corte));
        proceso.agregar("ESTADO", estudiante.getNombreCompleto() + " " + resultado.substring(corte + 2));
        tabla.refrescar(control.listarTodos());
        pestanas.setSelectedIndex(0);
        formulario.limpiar();
        acciones.permitirSeleccion(false);
    }

    // El mediador revisa al estudiante elegido y ajusta los demas paneles
    private void seleccionar(String id) {
        Optional<Estudiante> encontrado = id == null ? Optional.empty() : control.buscar(id);
        if (!encontrado.isPresent()) {
            return;
        }
        Estudiante estudiante = encontrado.get();
        formulario.mostrar(estudiante);
        estados.mostrar(estudiante.getNombreCompleto() + " (" + id + ")", estudiante.getEstado().getNombre());
        acciones.permitirSeleccion(true);
        proceso.agregar("MEDIADOR", "Tabla avisa: " + estudiante.getNombreCompleto() + ", estado "
                + estudiante.getEstado().getNombre());
    }

    private void limpiar() {
        formulario.limpiar();
        tabla.refrescar(control.listarTodos());
        estados.mostrar("Ningún estudiante seleccionado", null);
        acciones.permitirSeleccion(false);
    }

    private void iniciarPasos() {
        acciones.permitirTodo(false);
        temporizador.start();
    }

    private void siguientePaso() {
        Runnable paso = pasos.poll();
        if (paso != null) {
            paso.run();
        }
        if (pasos.isEmpty()) {
            temporizador.stop();
            acciones.permitirTodo(true);
            acciones.permitirSeleccion(tabla.getSeleccionado() != null);
        }
    }
}

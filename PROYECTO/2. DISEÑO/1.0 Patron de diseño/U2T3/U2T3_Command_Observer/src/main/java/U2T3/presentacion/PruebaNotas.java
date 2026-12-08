package U2T3.presentacion;

import U2T3.comando.ActualizarEstudianteComando;
import U2T3.comando.AgregarEstudianteComando;
import U2T3.comando.EliminarEstudianteComando;
import U2T3.comando.GenerarReporteComando;
import U2T3.comando.InvocadorComandos;
import U2T3.comando.ListarEstudiantesComando;
import U2T3.logica.ControlEstudiante;
import U2T3.observador.ObservadorConsola;

/**
 * CAPA: Presentacion
 * Prueba por consola del CRUD con los tres integrantes del grupo. Todo se hace con comandos
 * y la consola muestra los avisos como observador. Tambien prueba los errores de la tabla
 * de requerimientos: ID repetido, email sin formato y nota fuera de rango.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PruebaNotas {

    public static void main(String[] args) {
        ControlEstudiante control = new ControlEstudiante();
        InvocadorComandos invocador = new InvocadorComandos();
        invocador.agregarObservador(new ObservadorConsola());

        System.out.println("=== Agregar ===");
        invocador.agregarComando(new AgregarEstudianteComando(control, "L00000001", "Gómez", "Joffre",
                "joffre.gomez@ejemplo.com", 15, 16, 14));
        invocador.agregarComando(new AgregarEstudianteComando(control, "L00000002", "Flores", "Daniela",
                "daniela.flores@ejemplo.com", 12, 13, 14));
        invocador.agregarComando(new AgregarEstudianteComando(control, "L00000003", "Bolaños", "Luciana",
                "luciana.bolanos@ejemplo.com", 10, 14, 13));
        invocador.ejecutarTodos();

        System.out.println("\n=== Casos de error ===");
        invocador.agregarComando(new AgregarEstudianteComando(control, "L00000001", "Gómez", "Joffre",
                "joffre.gomez@ejemplo.com", 15, 16, 14));
        invocador.agregarComando(new ActualizarEstudianteComando(control, "L00000002", "Flores", "Daniela",
                "daniela.flores-ejemplo.com", 12, 13, 14));
        invocador.agregarComando(new ActualizarEstudianteComando(control, "L00000003", "Bolaños", "Luciana",
                "luciana.bolanos@ejemplo.com", 10, 25, 13));
        invocador.ejecutarTodos();

        System.out.println("\n=== Actualizar, eliminar y listar ===");
        invocador.agregarComando(new ActualizarEstudianteComando(control, "L00000002", "Flores", "Daniela",
                "dflores@ejemplo.com", 12, 13, 14));
        invocador.agregarComando(new EliminarEstudianteComando(control, "L00000003"));
        invocador.agregarComando(new ListarEstudiantesComando(control));
        invocador.agregarComando(new AgregarEstudianteComando(control, "L00000003", "Bolaños", "Luciana",
                "luciana.bolanos@ejemplo.com", 10, 14, 13));
        invocador.agregarComando(new ListarEstudiantesComando(control));
        invocador.ejecutarTodos();

        System.out.println("\n=== Reporte final ===");
        invocador.agregarComando(new GenerarReporteComando(control));
        invocador.ejecutarTodos();
        System.out.println("\nComandos ejecutados: " + invocador.getHistorial().size());
    }
}

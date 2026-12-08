package U2T3.presentacion;

import U2T3.logica.ControlEstudiante;

/**
 * CAPA: Presentacion
 * Prueba por consola del CRUD con los tres integrantes del grupo. Muestra los cambios
 * de estado (Nuevo, Aprobado, No aprobado) y los errores de la tabla de requerimientos.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PruebaNotas {

    public static void main(String[] args) {
        ControlEstudiante control = new ControlEstudiante();

        System.out.println("=== Agregar (todos empiezan en Nuevo) ===");
        System.out.println(control.agregar("L00000001", "Gómez", "Joffre", "joffre.gomez@ejemplo.com", 15, 16, 14));
        System.out.println(control.agregar("L00000002", "Flores", "Daniela", "daniela.flores@ejemplo.com", 12, 13, 14));
        System.out.println(control.agregar("L00000003", "Bolaños", "Luciana", "luciana.bolanos@ejemplo.com", 10, 14, 13));

        System.out.println("\n=== Casos de error ===");
        System.out.println(control.agregar("L00000001", "Gómez", "Joffre", "joffre.gomez@ejemplo.com", 15, 16, 14));
        System.out.println(control.actualizar("L00000002", "Flores", "Daniela", "daniela.flores-ejemplo.com", 12, 13, 14));
        System.out.println(control.actualizar("L00000003", "Bolaños", "Luciana", "luciana.bolanos@ejemplo.com", 10, 25, 13));

        System.out.println("\n=== Actualizar: cambios de estado ===");
        System.out.println(control.actualizar("L00000002", "Flores", "Daniela", "daniela.flores@ejemplo.com", 14, 15, 14));
        System.out.println(control.actualizar("L00000002", "Flores", "Daniela", "daniela.flores@ejemplo.com", 12, 13, 14));
        System.out.println(control.actualizar("L00000001", "Gómez", "Joffre", "jgomez@ejemplo.com", 15, 16, 14));

        System.out.println("\n=== Eliminar y listar ===");
        System.out.println(control.eliminar("L00000003"));
        System.out.println(control.listar());
        System.out.println(control.agregar("L00000003", "Bolaños", "Luciana", "luciana.bolanos@ejemplo.com", 10, 14, 13));
        System.out.println(control.listar());

        System.out.println("\n=== Reporte final ===");
        System.out.println(control.generarReporte());
    }
}

package U2T2.presentacion;

import U2T2.fachada.FachadaEstudiante;

/**
 * CAPA: Presentacion
 * Prueba por consola del registro, consulta, actualizacion y eliminacion.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PruebaCrudEstudiantes {
    public static void main(String[] args) {
        FachadaEstudiante control = new FachadaEstudiante();

        System.out.println("=== RF-01 Registrar ===");
        System.out.println(control.agregarEstudiante("L00000001", "Ana Torres", 20));
        System.out.println(control.agregarEstudiante("L00000002", "Luis Perez", 17));

        System.out.println("\n=== RF-05 Validar ===");
        System.out.println(control.agregarEstudiante("", "", -3));
        System.out.println(control.agregarEstudiante("L1234", "Pedro Diaz", 20));
        System.out.println(control.agregarEstudiante("X00000003", "Pedro Diaz", 20));
        System.out.println(control.agregarEstudiante("L00000003", "Pedro 123", 20));
        System.out.println(control.agregarEstudiante("L00000003", "Pedro Diaz", 150));
        System.out.println(control.agregarEstudiante("l00000003", "Pedro Diaz", 20));
        System.out.println(control.agregarEstudiante("L00000001", "Repetido", 22));

        System.out.println("\n=== RF-04 Consultar ===");
        control.listarTodos().forEach(System.out::println);

        System.out.println("\n=== RF-02 Actualizar ===");
        System.out.println(control.actualizarEstudiante("L00000001", "Ana Torres Actualizada", 21));
        System.out.println(control.actualizarEstudiante("L00000009", "No existe", 30));

        System.out.println("\n=== RF-03 Eliminar ===");
        System.out.println(control.eliminarEstudiante("L00000002"));
        System.out.println(control.eliminarEstudiante("L00000001"));

        System.out.println("\n=== Lista final ===");
        control.listarTodos().forEach(System.out::println);
    }
}

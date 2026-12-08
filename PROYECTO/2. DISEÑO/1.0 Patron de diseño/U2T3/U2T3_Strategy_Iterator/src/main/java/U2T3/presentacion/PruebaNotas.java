package U2T3.presentacion;

import U2T3.estrategia.EstrategiaReporte;
import U2T3.estrategia.ReporteAprobados;
import U2T3.estrategia.ReporteGeneral;
import U2T3.estrategia.ReporteNoAprobados;
import U2T3.iterador.IteradorEstudiante;
import U2T3.logica.ControlEstudiante;
import U2T3.modelo.Estudiante;

/**
 * CAPA: Presentacion
 * Prueba por consola del CRUD con los tres integrantes del grupo. Prueba los errores de la
 * tabla de requerimientos y usa las tres estrategias (General, Aprobados y No aprobados)
 * al listar con el iterador y al generar el reporte.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PruebaNotas {

    public static void main(String[] args) {
        ControlEstudiante control = new ControlEstudiante();

        System.out.println("=== Agregar ===");
        System.out.println(control.agregar("L00000001", "Gómez", "Joffre", "joffre.gomez@ejemplo.com", 15, 16, 14));
        System.out.println(control.agregar("L00000002", "Flores", "Daniela", "daniela.flores@ejemplo.com", 12, 13, 14));
        System.out.println(control.agregar("L00000003", "Bolaños", "Luciana", "luciana.bolanos@ejemplo.com", 10, 14, 13));

        System.out.println("\n=== Casos de error ===");
        System.out.println(control.agregar("L00000001", "Gómez", "Joffre", "joffre.gomez@ejemplo.com", 15, 16, 14));
        System.out.println(control.actualizar("L00000002", "Flores", "Daniela", "daniela.flores-ejemplo.com", 12, 13, 14));
        System.out.println(control.actualizar("L00000003", "Bolaños", "Luciana", "luciana.bolanos@ejemplo.com", 10, 25, 13));

        System.out.println("\n=== Actualizar y eliminar ===");
        System.out.println(control.actualizar("L00000002", "Flores", "Daniela", "dflores@ejemplo.com", 12, 13, 14));
        System.out.println(control.eliminar("L00000003"));
        System.out.println(control.listar());
        System.out.println(control.agregar("L00000003", "Bolaños", "Luciana", "luciana.bolanos@ejemplo.com", 10, 14, 13));

        for (EstrategiaReporte estrategia : new EstrategiaReporte[]{new ReporteGeneral(), new ReporteAprobados(),
                new ReporteNoAprobados()}) {
            control.setEstrategia(estrategia);
            System.out.println("\n=== Listar con la estrategia " + estrategia.getNombre() + " ===");
            imprimir(control.crearIteradorDelGrupo());
            System.out.println(control.calcularGrupo());
            System.out.println("\n--- Reporte con la estrategia " + estrategia.getNombre() + " ---");
            System.out.println(control.generarReporte());
        }
    }

    private static void imprimir(IteradorEstudiante iterador) {
        while (iterador.tieneSiguiente()) {
            Estudiante e = iterador.siguiente();
            System.out.println(e.getNombreCompleto() + " | promedio " + ControlEstudiante.formato(e.getPromedio())
                    + " | " + e.getResultado());
        }
    }
}

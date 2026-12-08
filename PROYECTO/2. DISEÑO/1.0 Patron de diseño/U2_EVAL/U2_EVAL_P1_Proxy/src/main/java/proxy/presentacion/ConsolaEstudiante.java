package proxy.presentacion;

import proxy.modelo.Estudiante;
import proxy.servicio.EstudianteServicio;
import java.util.Locale;
import java.util.Scanner;

/**
 * Patron Proxy
 * @author Joffre Gómez
 */
public class ConsolaEstudiante {
    private final EstudianteServicio servicio;
    private final Scanner entrada = new Scanner(System.in);

    public ConsolaEstudiante(EstudianteServicio servicio) {
        this.servicio = servicio;
    }

    public void iniciar() {
        System.out.println("=== Registro de estudiantes (patron Proxy) ===");
        String opcion = "s";
        while (opcion.equalsIgnoreCase("s")) {
            ingresarEstudiante();
            System.out.print("Desea ingresar otro estudiante? (s/n): ");
            opcion = leer();
        }
        System.out.println("\nEstudiantes registrados:");
        for (Estudiante e : servicio.listar()) {
            System.out.println("  " + e);
        }
        System.out.println("Fin del programa.");
    }

    private void ingresarEstudiante() {
        System.out.println("\n--- Nuevo estudiante ---");
        System.out.print("ID: ");
        String id = leer();
        System.out.print("Apellidos: ");
        String apellidos = leer();
        System.out.print("Nombres: ");
        String nombres = leer();
        System.out.print("Email: ");
        String email = leer();
        double p1 = leerNota("notaP1");
        double p2 = leerNota("notaP2");
        double p3 = leerNota("notaP3");
        try {
            Estudiante e = servicio.registrar(new Estudiante(id, apellidos, nombres, email, p1, p2, p3));
            System.out.println("Promedio: " + String.format(Locale.US, "%.2f", e.getPromedio()));
            System.out.println("Resultado: " + e.getResultado());
        } catch (IllegalArgumentException ex) {
            System.out.println("Error: " + ex.getMessage() + " El estudiante no se registro.");
        }
    }

    private double leerNota(String nombre) {
        System.out.print(nombre + ": ");
        try {
            return Double.parseDouble(leer().replace(',', '.'));
        } catch (NumberFormatException ex) {
            return Double.NaN;
        }
    }

    private String leer() {
        return entrada.hasNextLine() ? entrada.nextLine().trim() : "n";
    }

    public static void main(String[] args) {
        new ConsolaEstudiante(EstudianteServicio.crear()).iniciar();
    }
}

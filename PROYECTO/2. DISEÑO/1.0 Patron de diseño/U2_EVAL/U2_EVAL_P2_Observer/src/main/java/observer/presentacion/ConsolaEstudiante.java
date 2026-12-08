package observer.presentacion;

import observer.logica.ControlEstudiante;
import observer.modelo.Estudiante;
import observer.observador.Observador;
import observer.observador.VistaPromedio;
import observer.observador.VistaResultado;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Scanner;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public class ConsolaEstudiante {
    private final ControlEstudiante control = new ControlEstudiante();
    private final Scanner entrada = new Scanner(System.in);
    private final List<Observador> observadores = new ArrayList<>();
    private final Observador vistaPromedio = new VistaPromedio();
    private final Observador vistaResultado = new VistaResultado();

    public void iniciar() {
        observadores.add(vistaPromedio);
        observadores.add(vistaResultado);
        System.out.println("=== Registro de estudiantes (patron Observer) ===");
        String opcion = "";
        while (!opcion.equals("3")) {
            System.out.println("\n1. Ingresar estudiante");
            System.out.println("2. " + (observadores.contains(vistaResultado) ? "Quitar" : "Agregar") + " VistaResultado");
            System.out.println("3. Terminar");
            System.out.print("Opcion: ");
            opcion = leer();
            if (opcion.equals("1")) {
                ingresarEstudiante();
            } else if (opcion.equals("2")) {
                cambiarVistaResultado();
            }
        }
        System.out.println("\nEstudiantes registrados:");
        for (Estudiante e : control.listar()) {
            System.out.println("  " + e.getId() + " | " + e.getApellidos() + " " + e.getNombres() + " | Promedio: "
                    + String.format(Locale.US, "%.2f", e.calcularPromedio()));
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
            control.validarDatos(id, apellidos, nombres, email);
            Estudiante estudiante = new Estudiante(id, apellidos, nombres, email);
            for (Observador observador : observadores) {
                estudiante.agregarObservador(observador);
            }
            estudiante.setNotas(p1, p2, p3);
            control.registrar(estudiante);
            System.out.println("Estudiante registrado. Observadores avisados: " + observadores.size());
        } catch (IllegalArgumentException ex) {
            System.out.println("Error: " + ex.getMessage() + " No se notifico a los observadores.");
        }
    }

    private void cambiarVistaResultado() {
        if (observadores.remove(vistaResultado)) {
            System.out.println("Se quito VistaResultado.");
        } else {
            observadores.add(vistaResultado);
            System.out.println("Se agrego VistaResultado.");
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
        return entrada.hasNextLine() ? entrada.nextLine().trim() : "3";
    }

    public static void main(String[] args) {
        new ConsolaEstudiante().iniciar();
    }
}

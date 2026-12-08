package U2T3.modelo;

import U2T3.estado.EstadoEstudiante;
import U2T3.estado.EstadoNuevo;

/**
 * CAPA: Modelo
 * Representa al estudiante con los campos de la tabla de requerimientos:
 * id, apellidos, nombres, email, las tres notas, el promedio y el resultado.
 * Patron State: Context. Su resultado lo decide el estado en el que esta (Nuevo, Aprobado o No aprobado).
 *
 * @author Grupo 7 - NRC 36838
 */
public class Estudiante {
    private final String id;
    private String apellidos;
    private String nombres;
    private String email;
    private double notaP1;
    private double notaP2;
    private double notaP3;
    private double promedio;
    private String resultado;
    private EstadoEstudiante estado = new EstadoNuevo();

    public Estudiante(String id, String apellidos, String nombres, String email,
                      double notaP1, double notaP2, double notaP3) {
        this.id = id;
        this.apellidos = apellidos;
        this.nombres = nombres;
        this.email = email;
        this.notaP1 = notaP1;
        this.notaP2 = notaP2;
        this.notaP3 = notaP3;
    }

    public String getId() { return id; }

    public String getApellidos() { return apellidos; }
    public void setApellidos(String apellidos) { this.apellidos = apellidos; }

    public String getNombres() { return nombres; }
    public void setNombres(String nombres) { this.nombres = nombres; }

    public String getEmail() { return email; }
    public void setEmail(String email) { this.email = email; }

    public double getNotaP1() { return notaP1; }
    public double getNotaP2() { return notaP2; }
    public double getNotaP3() { return notaP3; }

    public void setNotas(double notaP1, double notaP2, double notaP3) {
        this.notaP1 = notaP1;
        this.notaP2 = notaP2;
        this.notaP3 = notaP3;
    }

    public double getPromedio() { return promedio; }
    public void setPromedio(double promedio) { this.promedio = promedio; }

    public String getResultado() { return resultado; }
    public void setResultado(String resultado) { this.resultado = resultado; }

    public String getNombreCompleto() {
        return apellidos + " " + nombres;
    }

    @Override
    public String toString() {
        return "Estudiante [ID=" + id + ", " + getNombreCompleto() + ", Promedio=" + promedio + ", " + resultado + "]";
    }

    // Patron State: el estudiante le pasa el pedido a su estado actual
    public String evaluar() {
        return estado.evaluar(this);
    }

    public EstadoEstudiante getEstado() {
        return estado;
    }

    public void setEstado(EstadoEstudiante estado) {
        this.estado = estado;
    }
}

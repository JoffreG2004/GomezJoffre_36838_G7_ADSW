package proxy.modelo;

/**
 * Patron Proxy
 * @author Joffre Gómez
 */
public class Estudiante {
    private String id;
    private String apellidos;
    private String nombres;
    private String email;
    private double notaP1;
    private double notaP2;
    private double notaP3;
    private double promedio;
    private String resultado;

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

    public String getId() {
        return id;
    }

    public String getApellidos() {
        return apellidos;
    }

    public String getNombres() {
        return nombres;
    }

    public String getEmail() {
        return email;
    }

    public double getNotaP1() {
        return notaP1;
    }

    public double getNotaP2() {
        return notaP2;
    }

    public double getNotaP3() {
        return notaP3;
    }

    public double getPromedio() {
        return promedio;
    }

    public String getResultado() {
        return resultado;
    }

    public void setPromedio(double promedio) {
        this.promedio = promedio;
    }

    public void setResultado(String resultado) {
        this.resultado = resultado;
    }

    @Override
    public String toString() {
        return id + " | " + apellidos + " " + nombres + " | " + email + " | Promedio: "
                + String.format(java.util.Locale.US, "%.2f", promedio) + " | " + resultado;
    }
}

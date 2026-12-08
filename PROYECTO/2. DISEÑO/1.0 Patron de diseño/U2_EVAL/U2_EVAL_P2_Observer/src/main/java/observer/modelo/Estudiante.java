package observer.modelo;

import observer.observador.Observador;
import observer.observador.Sujeto;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.ArrayList;
import java.util.List;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public class Estudiante implements Sujeto {
    public static final double NOTA_APROBACION = 14.0;

    private String id;
    private String apellidos;
    private String nombres;
    private String email;
    private double notaP1;
    private double notaP2;
    private double notaP3;
    private final List<Observador> observadores = new ArrayList<>();

    public Estudiante(String id, String apellidos, String nombres, String email) {
        this.id = id;
        this.apellidos = apellidos;
        this.nombres = nombres;
        this.email = email;
    }

    @Override
    public void agregarObservador(Observador observador) {
        observadores.add(observador);
    }

    @Override
    public void quitarObservador(Observador observador) {
        observadores.remove(observador);
    }

    @Override
    public void notificarObservadores() {
        for (Observador observador : observadores) {
            observador.actualizar(this);
        }
    }

    public void setNotas(double notaP1, double notaP2, double notaP3) {
        validarNota("notaP1", notaP1);
        validarNota("notaP2", notaP2);
        validarNota("notaP3", notaP3);
        this.notaP1 = notaP1;
        this.notaP2 = notaP2;
        this.notaP3 = notaP3;
        notificarObservadores();
    }

    public double calcularPromedio() {
        BigDecimal suma = BigDecimal.valueOf(notaP1).add(BigDecimal.valueOf(notaP2)).add(BigDecimal.valueOf(notaP3));
        return suma.divide(BigDecimal.valueOf(3), 2, RoundingMode.HALF_UP).doubleValue();
    }

    public boolean estaAprobado() {
        return calcularPromedio() >= NOTA_APROBACION;
    }

    private void validarNota(String nombre, double nota) {
        if (!(nota >= 0 && nota <= 20)) {
            throw new IllegalArgumentException("La " + nombre + " esta fuera de rango, debe estar entre 0 y 20.");
        }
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

    public void setApellidos(String apellidos) {
        this.apellidos = apellidos;
    }

    public void setNombres(String nombres) {
        this.nombres = nombres;
    }

    public void setEmail(String email) {
        this.email = email;
    }
}

package observer.logica;

import observer.modelo.Estudiante;
import java.util.ArrayList;
import java.util.List;

/**
 * Patron Observer
 * @author Joffre Gómez
 */
public class ControlEstudiante {
    private static final String FORMATO_EMAIL = "[^@\\s]+@[^@\\s]+\\.[^@\\s]+";
    private final List<Estudiante> estudiantes = new ArrayList<>();

    public void validarDatos(String id, String apellidos, String nombres, String email) {
        if (vacio(id)) {
            throw new IllegalArgumentException("El ID es obligatorio.");
        }
        if (consultar(id) != null) {
            throw new IllegalArgumentException("Ya existe un estudiante con el ID " + id + ".");
        }
        if (vacio(apellidos) || vacio(nombres)) {
            throw new IllegalArgumentException("Los apellidos y los nombres son obligatorios.");
        }
        if (vacio(email) || !email.trim().matches(FORMATO_EMAIL)) {
            throw new IllegalArgumentException("El email \"" + email + "\" no tiene un formato valido (usuario@dominio).");
        }
    }

    public void registrar(Estudiante estudiante) {
        estudiantes.add(estudiante);
    }

    public Estudiante consultar(String id) {
        for (Estudiante e : estudiantes) {
            if (e.getId().equals(id)) {
                return e;
            }
        }
        return null;
    }

    public List<Estudiante> listar() {
        return new ArrayList<>(estudiantes);
    }

    public void actualizar(String id, double notaP1, double notaP2, double notaP3) {
        Estudiante e = consultar(id);
        if (e == null) {
            throw new IllegalArgumentException("No existe un estudiante con el ID " + id + ".");
        }
        e.setNotas(notaP1, notaP2, notaP3);
    }

    public boolean eliminar(String id) {
        return estudiantes.removeIf(e -> e.getId().equals(id));
    }

    private boolean vacio(String texto) {
        return texto == null || texto.trim().isEmpty();
    }
}

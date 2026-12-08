package proxy.servicio;

import proxy.modelo.Estudiante;
import java.util.List;

/**
 * Patron Proxy
 * @author Joffre Gómez
 */
public class EstudianteServicioProxy implements EstudianteServicio {
    private static final String FORMATO_EMAIL = "[^@\\s]+@[^@\\s]+\\.[^@\\s]+";
    private final EstudianteServicioReal servicioReal;

    public EstudianteServicioProxy() {
        this.servicioReal = new EstudianteServicioReal();
    }

    @Override
    public Estudiante registrar(Estudiante estudiante) {
        validar(estudiante);
        if (servicioReal.consultar(estudiante.getId()) != null) {
            rechazar("Ya existe un estudiante con el ID " + estudiante.getId() + ".");
        }
        System.out.println("  [Proxy] Datos validos, se delega al servicio real.");
        return servicioReal.registrar(estudiante);
    }

    @Override
    public Estudiante consultar(String id) {
        return servicioReal.consultar(id);
    }

    @Override
    public List<Estudiante> listar() {
        return servicioReal.listar();
    }

    @Override
    public Estudiante actualizar(Estudiante estudiante) {
        validar(estudiante);
        if (servicioReal.consultar(estudiante.getId()) == null) {
            rechazar("No existe un estudiante con el ID " + estudiante.getId() + ".");
        }
        System.out.println("  [Proxy] Datos validos, se delega al servicio real.");
        return servicioReal.actualizar(estudiante);
    }

    @Override
    public boolean eliminar(String id) {
        if (servicioReal.consultar(id) == null) {
            rechazar("No existe un estudiante con el ID " + id + ".");
        }
        return servicioReal.eliminar(id);
    }

    private void validar(Estudiante e) {
        if (vacio(e.getId())) {
            rechazar("El ID es obligatorio.");
        }
        if (vacio(e.getApellidos()) || vacio(e.getNombres())) {
            rechazar("Los apellidos y los nombres son obligatorios.");
        }
        if (vacio(e.getEmail()) || !e.getEmail().trim().matches(FORMATO_EMAIL)) {
            rechazar("El email \"" + e.getEmail() + "\" no tiene un formato valido (usuario@dominio).");
        }
        double[] notas = {e.getNotaP1(), e.getNotaP2(), e.getNotaP3()};
        String[] nombres = {"notaP1", "notaP2", "notaP3"};
        for (int i = 0; i < notas.length; i++) {
            if (!(notas[i] >= 0 && notas[i] <= 20)) {
                rechazar("La " + nombres[i] + " esta fuera de rango, debe estar entre 0 y 20.");
            }
        }
    }

    private void rechazar(String mensaje) {
        System.out.println("  [Proxy] Dato invalido, no se invoca al servicio real.");
        throw new IllegalArgumentException(mensaje);
    }

    private boolean vacio(String texto) {
        return texto == null || texto.trim().isEmpty();
    }
}

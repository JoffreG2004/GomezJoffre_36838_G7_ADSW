package U2T2.presentacion;

import U2T2.abstraccion.EstudianteServicio;
import U2T2.abstraccion.EstudianteServicioBasico;
import U2T2.fachada.FachadaEstudiante;
import U2T2.implementacion.EstudianteRepositorio;
import U2T2.implementacion.EstudianteRepositorioMemoria;
import U2T2.modelo.Estudiante;
import U2T2.observador.ObservadorEstudiante;
import java.util.List;
import java.util.Optional;

/**
 * CAPA: Presentacion
 * Prueba por consola de los patrones Observer, Fachada y Bridge.
 *
 * @author Grupo 7 - NRC 36838
 */
public class PruebaPatrones {

    // Observador de prueba: cuenta e imprime los avisos que recibe
    static class ObservadorPrueba implements ObservadorEstudiante {
        private final String nombre;
        private int avisos = 0;

        ObservadorPrueba(String nombre) {
            this.nombre = nombre;
        }

        @Override
        public void actualizar() {
            avisos++;
            System.out.println("   -> " + nombre + " recibio el aviso numero " + avisos);
        }
    }

    // Implementacion de prueba del Bridge: usa la memoria e imprime cada llamada
    static class RepositorioPrueba implements EstudianteRepositorio {
        private final EstudianteRepositorioMemoria memoria = new EstudianteRepositorioMemoria();

        @Override
        public boolean crear(Estudiante estudiante) {
            System.out.println("   [RepositorioPrueba] crear " + estudiante.getId());
            return memoria.crear(estudiante);
        }

        @Override
        public List<Estudiante> listar() {
            System.out.println("   [RepositorioPrueba] listar");
            return memoria.listar();
        }

        @Override
        public Optional<Estudiante> buscarPorId(String id) {
            System.out.println("   [RepositorioPrueba] buscarPorId " + id);
            return memoria.buscarPorId(id);
        }

        @Override
        public boolean actualizar(String id, String nombres, int edad) {
            System.out.println("   [RepositorioPrueba] actualizar " + id);
            return memoria.actualizar(id, nombres, edad);
        }

        @Override
        public boolean eliminar(String id) {
            System.out.println("   [RepositorioPrueba] eliminar " + id);
            return memoria.eliminar(id);
        }
    }

    public static void main(String[] args) {
        FachadaEstudiante fachada = new FachadaEstudiante();
        ObservadorPrueba tabla = new ObservadorPrueba("Observador 1 (tabla)");
        ObservadorPrueba contador = new ObservadorPrueba("Observador 2 (contador)");
        fachada.suscribir(tabla);
        fachada.suscribir(contador);

        System.out.println("=== P1 Observer: dos observadores suscritos ===");
        System.out.println(fachada.agregarEstudiante("L00000001", "Gómez Joffre", 22));
        System.out.println(fachada.agregarEstudiante("L00000003", "Bolaños Luciana", 17));

        System.out.println("\n=== P2 Operaciones invalidas: no se avisa a nadie ===");
        System.out.println(fachada.agregarEstudiante("L00000001", "Gómez Joffre", 22));
        System.out.println(fachada.eliminarEstudiante("L00000003"));
        System.out.println(fachada.actualizarEstudiante("L00000009", "Flores Daniela", 21));
        System.out.println(fachada.agregarEstudiante("L0043903", "Flores Daniela", 21));
        System.out.println("Avisos: tabla=" + tabla.avisos + ", contador=" + contador.avisos);

        System.out.println("\n=== P3 Bridge: el mismo servicio con otra implementacion ===");
        EstudianteServicio servicio = new EstudianteServicioBasico(new RepositorioPrueba());
        System.out.println("Crear: " + servicio.crearEstudiante("L00000002", "Flores Daniela", 21));
        System.out.println("Lista: " + servicio.listarEstudiantes());
    }
}

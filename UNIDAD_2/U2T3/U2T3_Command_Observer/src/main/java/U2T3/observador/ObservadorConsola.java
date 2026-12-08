package U2T3.observador;

/**
 * Patron Observer: Concrete Observer.
 * Muestra en la consola cada aviso del proceso.
 *
 * @author Grupo 7 - NRC 36838
 */
public class ObservadorConsola implements ObservadorProceso {
    @Override
    public void actualizar(String tipo, String mensaje) {
        System.out.println("[" + tipo + "] " + mensaje);
    }
}

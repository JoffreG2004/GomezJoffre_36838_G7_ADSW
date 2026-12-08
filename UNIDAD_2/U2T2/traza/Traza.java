package U2T2.traza;

import java.util.ArrayList;
import java.util.List;

/**
 * Bitacora de demostracion.
 * Las clases de los patrones escriben aqui lo que van haciendo y la pantalla
 * de cada patron lo muestra en su recuadro con un diagrama animado.
 * No forma parte de ningun patron, solo sirve para ver el recorrido de cada operacion.
 *
 * @author Grupo 7 - NRC 36838
 */
public final class Traza {
    public static final String BRIDGE = "Bridge";
    public static final String FACHADA = "Fachada";
    public static final String OBSERVER = "Observer";

    // Quien recibe los mensajes (la pantalla abierta).
    // "elemento" indica que parte del diagrama se ilumina, por ejemplo "PUENTE" o "FACHADA>CONTROL".
    public interface Destino {
        void mostrar(String patron, String elemento, String mensaje);
    }

    private static final int MAX_PENDIENTES = 50;
    private static final List<String[]> pendientes = new ArrayList<>();
    private static Destino destino;

    private Traza() {
    }

    // Si todavia no hay pantalla conectada, el mensaje espera en la lista de pendientes
    public static void registrar(String patron, String elemento, String mensaje) {
        if (destino == null) {
            if (pendientes.size() == MAX_PENDIENTES) {
                pendientes.remove(0);
            }
            pendientes.add(new String[]{patron, elemento, mensaje});
            return;
        }
        destino.mostrar(patron, elemento, mensaje);
    }

    // La pantalla se conecta y recibe tambien los mensajes que estaban esperando
    public static void conectar(Destino nuevoDestino) {
        destino = nuevoDestino;
        for (String[] mensaje : pendientes) {
            destino.mostrar(mensaje[0], mensaje[1], mensaje[2]);
        }
        pendientes.clear();
    }
}

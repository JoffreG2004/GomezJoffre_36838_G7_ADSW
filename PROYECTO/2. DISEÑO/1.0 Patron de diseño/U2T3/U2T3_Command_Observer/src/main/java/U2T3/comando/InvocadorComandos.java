package U2T3.comando;

import U2T3.observador.ObservadorProceso;
import U2T3.observador.SujetoProceso;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Deque;
import java.util.List;

/**
 * Patron Command: Invoker.
 * Guarda los comandos en una cola y los ejecuta en orden. No sabe que hace cada comando.
 * Patron Observer: Concrete Subject.
 * Cada vez que encola o ejecuta un comando avisa a sus observadores.
 *
 * @author Grupo 7 - NRC 36838
 */
public class InvocadorComandos implements SujetoProceso {
    private final Deque<Comando> pendientes = new ArrayDeque<>();
    private final List<String> historial = new ArrayList<>();
    private final List<ObservadorProceso> observadores = new ArrayList<>();

    public void agregarComando(Comando comando) {
        pendientes.add(comando);
        notificarObservadores("EN_COLA", comando.getDescripcion());
    }

    // Ejecuta el primer comando de la cola y avisa el resultado
    public boolean ejecutarSiguiente() {
        Comando comando = pendientes.poll();
        if (comando == null) {
            return false;
        }
        notificarObservadores("EJECUTANDO", comando.getDescripcion());
        String resultado = comando.ejecutar();
        historial.add(comando.getDescripcion());
        String tipo = resultado.startsWith("Error") ? "ERROR"
                : comando instanceof GenerarReporteComando ? "REPORTE" : "RESULTADO";
        notificarObservadores(tipo, resultado);
        return true;
    }

    public void ejecutarTodos() {
        while (ejecutarSiguiente()) {
            // se ejecutan en el mismo orden en que entraron
        }
    }

    public List<String> getPendientes() {
        List<String> descripciones = new ArrayList<>();
        for (Comando comando : pendientes) {
            descripciones.add(comando.getDescripcion());
        }
        return descripciones;
    }

    public List<String> getHistorial() {
        return new ArrayList<>(historial);
    }

    @Override
    public void agregarObservador(ObservadorProceso observador) {
        observadores.add(observador);
    }

    @Override
    public void quitarObservador(ObservadorProceso observador) {
        observadores.remove(observador);
    }

    @Override
    public void notificarObservadores(String tipo, String mensaje) {
        for (ObservadorProceso observador : observadores) {
            observador.actualizar(tipo, mensaje);
        }
    }
}

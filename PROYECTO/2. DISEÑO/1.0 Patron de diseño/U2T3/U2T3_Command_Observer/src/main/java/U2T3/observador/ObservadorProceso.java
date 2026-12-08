package U2T3.observador;

/**
 * Patron Observer: Observer.
 * Cualquier clase que quiera enterarse de lo que pasa en el proceso implementa esta interfaz.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface ObservadorProceso {
    // tipo: EN_COLA, EJECUTANDO, RESULTADO, ERROR o REPORTE
    void actualizar(String tipo, String mensaje);
}

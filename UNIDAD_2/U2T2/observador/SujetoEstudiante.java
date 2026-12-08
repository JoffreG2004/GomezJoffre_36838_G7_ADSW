package U2T2.observador;

/**
 * Subject del patron Observer.
 * Permite suscribir, quitar y avisar a los observadores.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface SujetoEstudiante {
    void agregarObservador(ObservadorEstudiante observador);

    void quitarObservador(ObservadorEstudiante observador);

    void notificarObservadores();
}

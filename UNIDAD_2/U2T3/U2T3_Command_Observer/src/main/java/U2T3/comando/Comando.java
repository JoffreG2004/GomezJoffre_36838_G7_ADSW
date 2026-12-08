package U2T3.comando;

/**
 * Patron Command: Command.
 * Cada accion del sistema se guarda como un objeto que se puede poner en cola y ejecutar despues.
 *
 * @author Grupo 7 - NRC 36838
 */
public interface Comando {
    String ejecutar();
    String getDescripcion();
}

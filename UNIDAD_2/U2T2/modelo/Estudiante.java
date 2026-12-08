package U2T2.modelo;

/**
 * CAPA: Modelo
 * Responsabilidad: representar al estudiante con su ID, Nombre y Edad.
 * Solo guarda datos, no tiene reglas de negocio.
 *
 * @author Grupo 7 - NRC 36838
 */
public class Estudiante {
    private String id;
    private String nombre;
    private int edad;

    public Estudiante(String id, String nombre, int edad) {
        this.id = id;
        this.nombre = nombre;
        this.edad = edad;
    }

    public String getId() { return id; }

    public String getNombre() { return nombre; }
    public void setNombre(String nombre) { this.nombre = nombre; }

    public int getEdad() { return edad; }
    public void setEdad(int edad) { this.edad = edad; }

    @Override
    public String toString() {
        return "Estudiante [ID=" + id + ", Nombre=" + nombre + ", Edad=" + edad + "]";
    }
}

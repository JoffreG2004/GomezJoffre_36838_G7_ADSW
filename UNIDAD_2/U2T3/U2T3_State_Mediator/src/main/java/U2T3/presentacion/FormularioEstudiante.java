package U2T3.presentacion;

import U2T3.modelo.Estudiante;
import javax.swing.*;
import java.awt.*;

/**
 * CAPA: Presentacion
 * Campos de la tabla de requerimientos: id, apellidos, nombres, email y las tres notas.
 * El promedio y el resultado no se editan, se ven en la tabla.
 *
 * @author Grupo 7 - NRC 36838
 */
class FormularioEstudiante extends JPanel {
    private final JTextField txtId;
    private final JTextField txtApellidos;
    private final JTextField txtNombres;
    private final JTextField txtEmail;
    private final JTextField txtP1;
    private final JTextField txtP2;
    private final JTextField txtP3;

    FormularioEstudiante() {
        Estilo.tarjeta(this, null);
        JPanel fila1 = new JPanel(new FlowLayout(FlowLayout.LEFT, 8, 2));
        fila1.setOpaque(false);
        txtId = Estilo.campo(fila1, "ID", 8);
        txtApellidos = Estilo.campo(fila1, "Apellidos", 12);
        txtNombres = Estilo.campo(fila1, "Nombres", 12);
        txtEmail = Estilo.campo(fila1, "Email", 16);
        JPanel fila2 = new JPanel(new FlowLayout(FlowLayout.LEFT, 8, 2));
        fila2.setOpaque(false);
        txtP1 = Estilo.campo(fila2, "Nota P1", 5);
        txtP2 = Estilo.campo(fila2, "Nota P2", 5);
        txtP3 = Estilo.campo(fila2, "Nota P3", 5);
        JLabel aviso = new JLabel("   El promedio y el resultado se calculan solos.");
        aviso.setFont(new Font("Segoe UI", Font.ITALIC, 12));
        aviso.setForeground(Estilo.GRIS);
        fila2.add(aviso);
        JPanel filas = new JPanel(new GridLayout(2, 1, 0, 4));
        filas.setOpaque(false);
        filas.add(fila1);
        filas.add(fila2);
        add(filas, BorderLayout.CENTER);
    }

    String getId() { return txtId.getText().trim(); }
    String getApellidos() { return txtApellidos.getText(); }
    String getNombres() { return txtNombres.getText(); }
    String getEmail() { return txtEmail.getText(); }

    // Una nota vacia o que no es numero llega como NaN y la logica la rechaza
    double[] getNotas() {
        return new double[]{leer(txtP1), leer(txtP2), leer(txtP3)};
    }

    private double leer(JTextField campo) {
        try {
            return Double.parseDouble(campo.getText().trim().replace(',', '.'));
        } catch (NumberFormatException ex) {
            return Double.NaN;
        }
    }

    void mostrar(Estudiante e) {
        txtId.setText(e.getId());
        txtApellidos.setText(e.getApellidos());
        txtNombres.setText(e.getNombres());
        txtEmail.setText(e.getEmail());
        txtP1.setText(nota(e.getNotaP1()));
        txtP2.setText(nota(e.getNotaP2()));
        txtP3.setText(nota(e.getNotaP3()));
    }

    private String nota(double valor) {
        return valor == Math.rint(valor) ? String.valueOf((int) valor) : String.valueOf(valor);
    }

    void limpiar() {
        for (JTextField campo : new JTextField[]{txtId, txtApellidos, txtNombres, txtEmail, txtP1, txtP2, txtP3}) {
            campo.setText("");
        }
    }
}

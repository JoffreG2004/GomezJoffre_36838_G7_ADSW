package U2T2.presentacion;

import javax.swing.*;
import java.awt.*;
import java.awt.geom.*;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Set;

/**
 * CAPA: Presentacion
 * Dibujo animado de las clases que participan en un patron. Cada paso de la
 * operacion ilumina una clase o hace viajar un paquete por una flecha.
 *
 * @author Grupo 7 - NRC 36838
 */
class DiagramaPatron extends JComponent {
    enum Icono { PANTALLA, PUERTA, ENGRANAJE, PORTAPAPELES, CAJA, BASE_DATOS, CAMPANA }

    private enum TipoFlecha { RECTA, PUENTE, CURVA }

    private static class Nodo {
        final String titulo;
        final String[] subtitulo;
        final Icono icono;
        final double fx;
        final double fy;

        Nodo(String titulo, String subtitulo, Icono icono, double fx, double fy) {
            this.titulo = titulo;
            this.subtitulo = subtitulo.split("\n");
            this.icono = icono;
            this.fx = fx;
            this.fy = fy;
        }
    }

    private static class Flecha {
        final String desde;
        final String hasta;
        final String etiqueta;
        final TipoFlecha tipo;

        Flecha(String desde, String hasta, String etiqueta, TipoFlecha tipo) {
            this.desde = desde;
            this.hasta = hasta;
            this.etiqueta = etiqueta;
            this.tipo = tipo;
        }
    }

    private static final int ANCHO_NODO = 124;
    private static final int ALTO_NODO = 74;
    private static final Color GRIS = new Color(0xB4, 0xBE, 0xCB);
    private static final Color TEXTO = new Color(0x1F, 0x3A, 0x5F);
    private static final Color TEXTO_SUAVE = new Color(0x5F, 0x6B, 0x7A);

    private final Color color;
    private final Map<String, Nodo> nodos = new LinkedHashMap<>();
    private final List<Flecha> flechas = new ArrayList<>();
    private final List<String[]> grupos = new ArrayList<>();
    private final Set<String> visitados = new HashSet<>();
    private final Timer animacion = new Timer(30, e -> avanzar());
    private String activo;
    private boolean alReves;
    private boolean puenteCreado;
    private double progreso = 1;

    DiagramaPatron(Color color) {
        this.color = color;
        setPreferredSize(new Dimension(520, 205));
        setOpaque(true);
        setBackground(Color.WHITE);
    }

    DiagramaPatron nodo(String id, String titulo, String subtitulo, Icono icono, double fx, double fy) {
        nodos.put(id, new Nodo(titulo, subtitulo, icono, fx, fy));
        return this;
    }

    DiagramaPatron flecha(String desde, String hasta, String etiqueta) {
        flechas.add(new Flecha(desde, hasta, etiqueta, TipoFlecha.RECTA));
        return this;
    }

    DiagramaPatron puente(String desde, String hasta, String etiqueta) {
        flechas.add(new Flecha(desde, hasta, etiqueta, TipoFlecha.PUENTE));
        return this;
    }

    DiagramaPatron curva(String desde, String hasta, String etiqueta) {
        flechas.add(new Flecha(desde, hasta, etiqueta, TipoFlecha.CURVA));
        return this;
    }

    // Recuadro punteado alrededor de varias clases (por ejemplo, el subsistema oculto)
    DiagramaPatron grupo(String titulo, String... ids) {
        String[] datos = new String[ids.length + 1];
        datos[0] = titulo;
        System.arraycopy(ids, 0, datos, 1, ids.length);
        grupos.add(datos);
        return this;
    }

    // Al empezar una operacion nueva se apagan las clases y flechas
    void reiniciar() {
        visitados.clear();
        activo = null;
        repaint();
    }

    // Ilumina una clase ("SERVICIO"), una flecha ("FACHADA>CONTROL") o el puente
    void activar(String clave) {
        if (clave.equals("PUENTE_CREAR")) {
            if (puenteCreado) {
                return;
            }
            puenteCreado = true;
        }
        activo = clave;
        alReves = false;
        if (buscarFlecha(clave) == null && clave.contains(">")) {
            alReves = true;
        }
        visitados.add(clave);
        progreso = 0;
        animacion.start();
    }

    private void avanzar() {
        progreso = Math.min(1, progreso + 0.05);
        if (progreso >= 1) {
            animacion.stop();
        }
        repaint();
    }

    private Flecha buscarFlecha(String clave) {
        for (Flecha f : flechas) {
            if (clave.equals(f.desde + ">" + f.hasta)) {
                return f;
            }
            if (f.tipo == TipoFlecha.PUENTE && (clave.equals("PUENTE") || clave.equals("PUENTE_CREAR"))) {
                return f;
            }
        }
        return null;
    }

    private Flecha flechaDeClave(String clave) {
        Flecha f = buscarFlecha(clave);
        if (f != null || !clave.contains(">")) {
            return f;
        }
        String[] partes = clave.split(">");
        return buscarFlecha(partes[1] + ">" + partes[0]);
    }

    private boolean nodoIluminado(String id) {
        if (id.equals(activo)) {
            return true;
        }
        Flecha f = activo == null ? null : flechaDeClave(activo);
        if (f != null && progreso >= 1) {
            String destino = alReves ? f.desde : f.hasta;
            return destino.equals(id);
        }
        return false;
    }

    private boolean nodoVisitado(String id) {
        for (String clave : visitados) {
            if (clave.equals(id) || clave.startsWith(id + ">") || clave.endsWith(">" + id)) {
                return true;
            }
        }
        return false;
    }

    private Rectangle2D caja(Nodo n) {
        double cx = n.fx * getWidth();
        double cy = n.fy * getHeight();
        return new Rectangle2D.Double(cx - ANCHO_NODO / 2.0, cy - ALTO_NODO / 2.0, ANCHO_NODO, ALTO_NODO);
    }

    @Override
    protected void paintComponent(Graphics g0) {
        Graphics2D g = (Graphics2D) g0.create();
        g.setRenderingHint(RenderingHints.KEY_ANTIALIASING, RenderingHints.VALUE_ANTIALIAS_ON);
        g.setRenderingHint(RenderingHints.KEY_TEXT_ANTIALIASING, RenderingHints.VALUE_TEXT_ANTIALIAS_ON);
        g.setColor(getBackground());
        g.fillRect(0, 0, getWidth(), getHeight());
        for (String[] grupo : grupos) {
            dibujarGrupo(g, grupo);
        }
        for (Flecha f : flechas) {
            dibujarFlecha(g, f);
        }
        for (Map.Entry<String, Nodo> e : nodos.entrySet()) {
            dibujarNodo(g, e.getKey(), e.getValue());
        }
        g.dispose();
    }

    private void dibujarGrupo(Graphics2D g, String[] grupo) {
        Rectangle2D total = null;
        for (int i = 1; i < grupo.length; i++) {
            Rectangle2D r = caja(nodos.get(grupo[i]));
            total = total == null ? r : total.createUnion(r);
        }
        if (total == null) {
            return;
        }
        RoundRectangle2D marco = new RoundRectangle2D.Double(total.getX() - 10, total.getY() - 18,
                total.getWidth() + 20, total.getHeight() + 26, 14, 14);
        g.setColor(new Color(0xF6, 0xF8, 0xFB));
        g.fill(marco);
        g.setColor(GRIS);
        g.setStroke(new BasicStroke(1.2f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND, 1, new float[]{5, 4}, 0));
        g.draw(marco);
        g.setFont(new Font("Segoe UI", Font.ITALIC, 11));
        g.setColor(TEXTO_SUAVE);
        g.drawString(grupo[0], (float) marco.getX() + 8, (float) marco.getY() + 12);
    }

    private void dibujarNodo(Graphics2D g, String id, Nodo n) {
        Rectangle2D r = caja(n);
        boolean iluminado = nodoIluminado(id);
        boolean visitado = nodoVisitado(id);
        RoundRectangle2D forma = new RoundRectangle2D.Double(r.getX(), r.getY(), r.getWidth(), r.getHeight(), 14, 14);
        g.setColor(new Color(0, 0, 0, 18));
        g.fill(new RoundRectangle2D.Double(r.getX() + 2, r.getY() + 3, r.getWidth(), r.getHeight(), 14, 14));
        g.setColor(iluminado ? aclarar(color, 6) : Color.WHITE);
        g.fill(forma);
        g.setColor(iluminado || visitado ? color : GRIS);
        g.setStroke(new BasicStroke(iluminado ? 2.6f : visitado ? 1.8f : 1.2f));
        g.draw(forma);

        Color colorIcono = iluminado || visitado ? color : TEXTO_SUAVE;
        dibujarIcono(g, n.icono, r.getCenterX() - 12, r.getY() + 7, colorIcono);

        g.setFont(new Font("Segoe UI", Font.BOLD, 12));
        g.setColor(iluminado ? color : TEXTO);
        centrar(g, n.titulo, r.getCenterX(), r.getY() + 46);
        g.setFont(new Font("Segoe UI", Font.PLAIN, 10));
        g.setColor(TEXTO_SUAVE);
        for (int i = 0; i < n.subtitulo.length; i++) {
            centrar(g, n.subtitulo[i], r.getCenterX(), r.getY() + 59 + i * 11);
        }
        if (iluminado && n.icono == Icono.CAMPANA) {
            dibujarOndas(g, r);
        }
    }

    // Ondas de aviso alrededor del sujeto del Observer
    private void dibujarOndas(Graphics2D g, Rectangle2D r) {
        g.setStroke(new BasicStroke(2f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        for (int i = 0; i < 3; i++) {
            double radio = 10 + i * 7 + progreso * 4;
            int alfa = (int) (200 - i * 55);
            g.setColor(new Color(color.getRed(), color.getGreen(), color.getBlue(), Math.max(alfa, 40)));
            double cx = r.getX() - 4;
            double cy = r.getCenterY();
            g.draw(new Arc2D.Double(cx - radio, cy - radio, radio * 2, radio * 2, 135, 90, Arc2D.OPEN));
        }
    }

    private void dibujarFlecha(Graphics2D g, Flecha f) {
        Rectangle2D a = caja(nodos.get(f.desde));
        Rectangle2D b = caja(nodos.get(f.hasta));
        String clave = f.desde + ">" + f.hasta;
        String claveInversa = f.hasta + ">" + f.desde;
        boolean esPuente = f.tipo == TipoFlecha.PUENTE;
        boolean activa = activo != null && (activo.equals(clave) || activo.equals(claveInversa)
                || (esPuente && (activo.equals("PUENTE") || activo.equals("PUENTE_CREAR"))));
        boolean visitada = visitados.contains(clave) || visitados.contains(claveInversa)
                || (esPuente && visitados.contains("PUENTE"));
        Color trazo = activa ? color : visitada ? aclarar(color, 2) : GRIS;

        if (esPuente) {
            dibujarPuente(g, a, b, f.etiqueta, trazo, activa);
            return;
        }
        Point2D p1;
        Point2D p2;
        Shape camino;
        Point2D control = null;
        if (f.tipo == TipoFlecha.CURVA) {
            p1 = new Point2D.Double(a.getCenterX(), a.getMaxY());
            p2 = new Point2D.Double(b.getCenterX(), b.getMaxY() + 2);
            control = new Point2D.Double((p1.getX() + p2.getX()) / 2, getHeight() + 28);
            camino = new QuadCurve2D.Double(p1.getX(), p1.getY(), control.getX(), control.getY(), p2.getX(), p2.getY());
        } else {
            p1 = borde(a, b);
            p2 = borde(b, a);
            camino = new Line2D.Double(p1, p2);
        }
        g.setColor(trazo);
        g.setStroke(new BasicStroke(activa ? 3f : 1.8f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        g.draw(camino);
        Point2D antes = control != null ? control : p1;
        punta(g, antes, p2, trazo);

        // Etiqueta de la flecha
        g.setFont(new Font("Segoe UI", activa ? Font.BOLD : Font.PLAIN, 10));
        g.setColor(activa ? color : TEXTO_SUAVE);
        Point2D medio = control != null ? puntoCurva(p1, control, p2, 0.5)
                : new Point2D.Double((p1.getX() + p2.getX()) / 2, (p1.getY() + p2.getY()) / 2);
        if (control != null) {
            centrar(g, f.etiqueta, medio.getX(), medio.getY() + 13);
        } else if (Math.abs(p2.getX() - p1.getX()) < Math.abs(p2.getY() - p1.getY())) {
            g.drawString(f.etiqueta, (float) medio.getX() + 10, (float) medio.getY() + 4);
        } else {
            String[] renglones = f.etiqueta.split("\n");
            for (int i = 0; i < renglones.length; i++) {
                centrar(g, renglones[i], medio.getX(), medio.getY() - 6 - (renglones.length - 1 - i) * 11);
            }
        }

        // Paquete que viaja por la flecha activa
        if (activa) {
            double t = alReves ? 1 - progreso : progreso;
            Point2D p = control != null ? puntoCurva(p1, control, p2, t)
                    : new Point2D.Double(p1.getX() + (p2.getX() - p1.getX()) * t, p1.getY() + (p2.getY() - p1.getY()) * t);
            paquete(g, p);
        }
    }

    // Puente: tablero con arco y tirantes. Mientras se crea, se dibuja de izquierda a derecha
    private void dibujarPuente(Graphics2D g, Rectangle2D a, Rectangle2D b, String etiqueta, Color trazo, boolean activo) {
        double y = a.getCenterY() + 6;
        double x1 = a.getMaxX() + 2;
        double x2 = b.getX() - 2;
        boolean creando = activo && "PUENTE_CREAR".equals(this.activo);
        double avance = creando ? progreso : 1;
        if (!puenteCreado) {
            g.setColor(GRIS);
            g.setStroke(new BasicStroke(1.4f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND, 1, new float[]{5, 5}, 0));
            g.draw(new Line2D.Double(x1, y, x2, y));
            g.setFont(new Font("Segoe UI", Font.ITALIC, 10));
            g.setColor(TEXTO_SUAVE);
            centrar(g, "puente sin crear", (x1 + x2) / 2, y + 16);
            return;
        }
        Shape recorte = g.getClip();
        g.clip(new Rectangle2D.Double(x1 - 4, 0, (x2 - x1 + 8) * avance, getHeight()));
        double medio = (x1 + x2) / 2;
        double alto = 26;
        QuadCurve2D arco = new QuadCurve2D.Double(x1, y, medio, y - alto * 2, x2, y);
        g.setColor(trazo);
        g.setStroke(new BasicStroke(activo ? 3f : 2f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        g.draw(arco);
        for (int i = 1; i <= 5; i++) {
            double t = i / 6.0;
            Point2D p = puntoCurva(new Point2D.Double(x1, y), new Point2D.Double(medio, y - alto * 2),
                    new Point2D.Double(x2, y), t);
            g.setStroke(new BasicStroke(1.2f));
            g.draw(new Line2D.Double(p.getX(), p.getY(), p.getX(), y));
        }
        g.setStroke(new BasicStroke(activo ? 5f : 4f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        g.draw(new Line2D.Double(x1, y, x2, y));
        g.setClip(recorte);
        punta(g, new Point2D.Double(x1, y), new Point2D.Double(x2, y), trazo);
        g.setFont(new Font("Segoe UI", activo ? Font.BOLD : Font.PLAIN, 10));
        g.setColor(activo ? color : TEXTO_SUAVE);
        centrar(g, etiqueta, medio, y + 16);
        if (activo && "PUENTE".equals(this.activo)) {
            paquete(g, new Point2D.Double(x1 + (x2 - x1) * progreso, y - 8));
        }
    }

    private void paquete(Graphics2D g, Point2D p) {
        Ellipse2D bola = new Ellipse2D.Double(p.getX() - 7, p.getY() - 7, 14, 14);
        g.setColor(Color.WHITE);
        g.fill(new Ellipse2D.Double(p.getX() - 9, p.getY() - 9, 18, 18));
        g.setColor(color);
        g.fill(bola);
        g.setColor(Color.WHITE);
        g.setStroke(new BasicStroke(1.4f));
        g.draw(new Line2D.Double(p.getX() - 3, p.getY() - 1.5, p.getX() + 3, p.getY() - 1.5));
        g.draw(new Line2D.Double(p.getX() - 3, p.getY() + 1.5, p.getX() + 3, p.getY() + 1.5));
    }

    private void punta(Graphics2D g, Point2D desde, Point2D hasta, Color c) {
        double angulo = Math.atan2(hasta.getY() - desde.getY(), hasta.getX() - desde.getX());
        Path2D p = new Path2D.Double();
        p.moveTo(hasta.getX(), hasta.getY());
        p.lineTo(hasta.getX() - 10 * Math.cos(angulo - 0.45), hasta.getY() - 10 * Math.sin(angulo - 0.45));
        p.lineTo(hasta.getX() - 10 * Math.cos(angulo + 0.45), hasta.getY() - 10 * Math.sin(angulo + 0.45));
        p.closePath();
        g.setColor(c);
        g.fill(p);
    }

    // Punto donde la linea entre los centros sale del rectangulo
    private static Point2D borde(Rectangle2D r, Rectangle2D hacia) {
        double cx = r.getCenterX();
        double cy = r.getCenterY();
        double dx = hacia.getCenterX() - cx;
        double dy = hacia.getCenterY() - cy;
        double tx = dx == 0 ? Double.MAX_VALUE : (r.getWidth() / 2 + 4) / Math.abs(dx);
        double ty = dy == 0 ? Double.MAX_VALUE : (r.getHeight() / 2 + 4) / Math.abs(dy);
        double t = Math.min(tx, ty);
        return new Point2D.Double(cx + dx * t, cy + dy * t);
    }

    private static Point2D puntoCurva(Point2D a, Point2D c, Point2D b, double t) {
        double x = (1 - t) * (1 - t) * a.getX() + 2 * (1 - t) * t * c.getX() + t * t * b.getX();
        double y = (1 - t) * (1 - t) * a.getY() + 2 * (1 - t) * t * c.getY() + t * t * b.getY();
        return new Point2D.Double(x, y);
    }

    private static void centrar(Graphics2D g, String texto, double cx, double y) {
        FontMetrics fm = g.getFontMetrics();
        g.drawString(texto, (float) (cx - fm.stringWidth(texto) / 2.0), (float) y);
    }

    // Mezcla el color con blanco (factor alto = mas claro)
    private static Color aclarar(Color c, int factor) {
        return new Color(255 - (255 - c.getRed()) / factor, 255 - (255 - c.getGreen()) / factor,
                255 - (255 - c.getBlue()) / factor);
    }

    // Iconos sencillos dibujados con figuras, dentro de un cuadro de 24 x 24
    private static void dibujarIcono(Graphics2D g, Icono icono, double x, double y, Color c) {
        g.setColor(c);
        g.setStroke(new BasicStroke(1.8f, BasicStroke.CAP_ROUND, BasicStroke.JOIN_ROUND));
        switch (icono) {
            case PANTALLA:
                g.draw(new RoundRectangle2D.Double(x, y + 1, 24, 16, 3, 3));
                g.draw(new Line2D.Double(x + 12, y + 17, x + 12, y + 21));
                g.draw(new Line2D.Double(x + 6, y + 22, x + 18, y + 22));
                g.draw(new Line2D.Double(x + 4, y + 6, x + 14, y + 6));
                g.draw(new Line2D.Double(x + 4, y + 10, x + 19, y + 10));
                break;
            case PUERTA:
                Path2D techo = new Path2D.Double();
                techo.moveTo(x, y + 8);
                techo.lineTo(x + 12, y);
                techo.lineTo(x + 24, y + 8);
                g.draw(techo);
                g.draw(new Rectangle2D.Double(x + 2, y + 8, 20, 15));
                g.fill(new RoundRectangle2D.Double(x + 9, y + 13, 6, 10, 2, 2));
                break;
            case ENGRANAJE:
                double cx = x + 12;
                double cy = y + 12;
                for (int i = 0; i < 8; i++) {
                    double ang = Math.PI / 4 * i;
                    g.draw(new Line2D.Double(cx + 7 * Math.cos(ang), cy + 7 * Math.sin(ang),
                            cx + 11 * Math.cos(ang), cy + 11 * Math.sin(ang)));
                }
                g.draw(new Ellipse2D.Double(cx - 7, cy - 7, 14, 14));
                g.draw(new Ellipse2D.Double(cx - 3, cy - 3, 6, 6));
                break;
            case PORTAPAPELES:
                g.draw(new RoundRectangle2D.Double(x + 3, y + 3, 18, 21, 3, 3));
                g.fill(new RoundRectangle2D.Double(x + 8, y, 8, 5, 2, 2));
                g.draw(new Line2D.Double(x + 7, y + 11, x + 17, y + 11));
                g.draw(new Line2D.Double(x + 7, y + 15, x + 17, y + 15));
                g.draw(new Line2D.Double(x + 7, y + 19, x + 13, y + 19));
                break;
            case CAJA:
                Path2D frente = new Path2D.Double();
                frente.moveTo(x + 2, y + 7);
                frente.lineTo(x + 12, y + 2);
                frente.lineTo(x + 22, y + 7);
                frente.lineTo(x + 22, y + 19);
                frente.lineTo(x + 12, y + 24);
                frente.lineTo(x + 2, y + 19);
                frente.closePath();
                g.draw(frente);
                g.draw(new Line2D.Double(x + 2, y + 7, x + 12, y + 12));
                g.draw(new Line2D.Double(x + 22, y + 7, x + 12, y + 12));
                g.draw(new Line2D.Double(x + 12, y + 12, x + 12, y + 24));
                break;
            case BASE_DATOS:
                g.draw(new Ellipse2D.Double(x + 2, y, 20, 7));
                g.draw(new Line2D.Double(x + 2, y + 3.5, x + 2, y + 20));
                g.draw(new Line2D.Double(x + 22, y + 3.5, x + 22, y + 20));
                g.draw(new Arc2D.Double(x + 2, y + 16.5, 20, 7, 180, 180, Arc2D.OPEN));
                g.draw(new Arc2D.Double(x + 2, y + 9, 20, 7, 180, 180, Arc2D.OPEN));
                break;
            default:
                Path2D campana = new Path2D.Double();
                campana.moveTo(x + 4, y + 18);
                campana.quadTo(x + 6, y + 15, x + 6, y + 10);
                campana.quadTo(x + 6, y + 3, x + 12, y + 3);
                campana.quadTo(x + 18, y + 3, x + 18, y + 10);
                campana.quadTo(x + 18, y + 15, x + 20, y + 18);
                campana.closePath();
                g.draw(campana);
                g.fill(new Ellipse2D.Double(x + 10, y + 19, 4, 4));
                g.draw(new Line2D.Double(x + 12, y, x + 12, y + 3));
                break;
        }
    }
}

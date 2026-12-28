using System.Net;
using System.Net.Mail;
using SCA.Datos;

namespace SCA.Logica.Servicios;

/// <summary>
/// Envía los correos de activación y de recuperación de contraseña.
///   - Si hay una cuenta de Gmail configurada (usuario y contraseña de aplicación), envía el correo real por SMTP.
///   - Si no, SIMULA el envío: guarda el correo en la carpeta CorreosEnviados, como texto (.txt) y con su diseño (.html).
/// La cuenta de Gmail viene de las credenciales de cada computadora (ver Conexion/CofreCredenciales.cs), que no se suben a GitHub.
/// </summary>
public class BuzonCorreo
{
    private readonly string carpeta;
    private readonly string usuarioGmail;
    private readonly string claveAplicacion;
    private readonly string[] dominiosAutorizados;

    public BuzonCorreo(string carpeta, string dominiosAutorizados, string? usuarioGmail = null, string? claveAplicacion = null)
    {
        this.carpeta = carpeta;
        this.dominiosAutorizados = dominiosAutorizados.ToLowerInvariant().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        this.usuarioGmail = (usuarioGmail ?? "").Trim();
        this.claveAplicacion = (claveAplicacion ?? "").Replace(" ", "");      // Google la muestra en cuatro grupos separados por espacios
        Directory.CreateDirectory(carpeta);
    }

    /// <summary>true si los correos salen de verdad por Gmail; false si se guardan como archivo.</summary>
    public bool EnvioReal => usuarioGmail != "" && claveAplicacion != "";

    /// <summary>true si el dominio del correo está autorizado por RBG (se configuran en appsettings.json).</summary>
    public bool DominioAutorizado(string correo) => dominiosAutorizados.Contains(correo[(correo.IndexOf('@') + 1)..]);
    public string Dominios => string.Join(", ", dominiosAutorizados);

    /// <summary>Envía el correo. Devuelve false si el servidor de correo no lo aceptó.</summary>
    public bool Enviar(string para, DatosCorreo correo)
    {
        if (EnvioReal)
        {
            try
            {
                using var smtp = new SmtpClient("smtp.gmail.com", 587) { EnableSsl = true, Timeout = 15000, Credentials = new NetworkCredential(usuarioGmail, claveAplicacion) };
                using var mensaje = PlantillaCorreo.Armar(new MailAddress(usuarioGmail, "SCA RBG"), new MailAddress(para), correo);
                smtp.Send(mensaje);
                return true;
            }
            catch (Exception e) when (e is SmtpException or FormatException)
            {
                Console.WriteLine($"No se pudo enviar el correo por Gmail. Revisa el internet, la cuenta y la contraseña de aplicación. Detalle: {e.Message}");      // la causa se ve en la consola, no en la pantalla
                return false;
            }
        }

        string archivo = Path.Combine(carpeta, $"{Reloj.Ahora:yyyyMMdd_HHmmss_fff}_{para.Replace('@', '_')}");
        File.WriteAllText(archivo + ".txt", $"Para: {para}\nAsunto: {correo.Asunto}\nFecha: {Reloj.Ahora:dd/MM/yyyy HH:mm}\n\n{PlantillaCorreo.Texto(correo)}\n");
        File.WriteAllText(archivo + ".html", PlantillaCorreo.Pagina(correo));
        return true;
    }
}

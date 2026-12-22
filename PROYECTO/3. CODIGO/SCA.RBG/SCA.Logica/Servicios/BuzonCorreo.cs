using System.Net;
using System.Net.Mail;
using SCA.Datos;

namespace SCA.Logica.Servicios;

/// <summary>
/// Envía los correos de activación y de recuperación de contraseña.
///   - Si hay una cuenta de Gmail configurada (usuario y contraseña de aplicación), envía el correo real por SMTP.
///   - Si no, SIMULA el envío: guarda el correo como archivo .txt en la carpeta CorreosEnviados.
/// La contraseña de Gmail nunca va en el código ni en appsettings.json: se guarda con "dotnet user-secrets"
/// o en una variable de entorno (ver README), así no se sube a GitHub.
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
        this.usuarioGmail = usuarioGmail ?? "";
        this.claveAplicacion = claveAplicacion ?? "";
        Directory.CreateDirectory(carpeta);
    }

    /// <summary>true si los correos salen de verdad por Gmail; false si se guardan como archivo.</summary>
    public bool EnvioReal => usuarioGmail != "" && claveAplicacion != "";

    /// <summary>true si el dominio del correo está autorizado por RBG (se configuran en appsettings.json).</summary>
    public bool DominioAutorizado(string correo) => dominiosAutorizados.Contains(correo[(correo.IndexOf('@') + 1)..]);
    public string Dominios => string.Join(", ", dominiosAutorizados);

    /// <summary>Envía el correo. Devuelve false si el servidor de correo no lo aceptó.</summary>
    public bool Enviar(string para, string asunto, string cuerpo)
    {
        if (EnvioReal)
        {
            try
            {
                using var smtp = new SmtpClient("smtp.gmail.com", 587) { EnableSsl = true, Credentials = new NetworkCredential(usuarioGmail, claveAplicacion) };
                smtp.Send(new MailMessage(usuarioGmail, para, asunto, cuerpo));
                return true;
            }
            catch (SmtpException) { return false; }
        }

        string archivo = Path.Combine(carpeta, $"{Reloj.Ahora:yyyyMMdd_HHmmss_fff}_{para.Replace('@', '_')}.txt");
        File.WriteAllText(archivo, $"Para: {para}\nAsunto: {asunto}\nFecha: {Reloj.Ahora:dd/MM/yyyy HH:mm}\n\n{cuerpo}\n");
        return true;
    }
}

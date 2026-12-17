using System.Net;
using System.Net.Mail;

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

    public BuzonCorreo(string carpeta, string? usuarioGmail = null, string? claveAplicacion = null)
    {
        this.carpeta = carpeta;
        this.usuarioGmail = usuarioGmail ?? "";
        this.claveAplicacion = claveAplicacion ?? "";
        Directory.CreateDirectory(carpeta);
    }

    /// <summary>true si los correos salen de verdad por Gmail; false si se guardan como archivo.</summary>
    public bool EnvioReal => usuarioGmail != "" && claveAplicacion != "";

    public void Enviar(string para, string asunto, string cuerpo)
    {
        if (EnvioReal)
        {
            using var smtp = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(usuarioGmail, claveAplicacion)
            };
            smtp.Send(new MailMessage(usuarioGmail, para, asunto, cuerpo));
            return;
        }

        string archivo = Path.Combine(carpeta, $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{para.Replace('@', '_')}.txt");
        File.WriteAllText(archivo, $"Para: {para}\nAsunto: {asunto}\nFecha: {DateTime.Now:dd/MM/yyyy HH:mm}\n\n{cuerpo}\n");
    }
}

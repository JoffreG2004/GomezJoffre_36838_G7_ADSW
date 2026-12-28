using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace SCA.Logica.Servicios;

/// <summary>Lo que cambia de un correo a otro. El botón y el enlace escrito llevan a la misma dirección.</summary>
public record DatosCorreo(string Asunto, string Titulo, string Texto, string Boton, string Enlace, string Vigencia, string Nota);

/// <summary>
/// Diseño de los correos del sistema: encabezado con el logo, título, texto y botón.
/// Los estilos van dentro de cada etiqueta y con tablas porque Gmail y Outlook no leen hojas de estilo.
/// </summary>
public static class PlantillaCorreo
{
    private const string Encabezado = "encabezado";
    private const string Letra = "font-family:Roboto,Arial,sans-serif;";

    /// <summary>Correo completo: el diseño y, para los programas que no lo muestran, el mismo contenido en texto.</summary>
    public static MailMessage Armar(MailAddress de, MailAddress para, DatosCorreo d)
    {
        var mensaje = new MailMessage(de, para) { Subject = d.Asunto, SubjectEncoding = Encoding.UTF8, Body = Texto(d), BodyEncoding = Encoding.UTF8 };
        var vista = AlternateView.CreateAlternateViewFromString(Html(d, "cid:" + Encabezado), Encoding.UTF8, MediaTypeNames.Text.Html);
        // La imagen viaja dentro del correo: así se ve sin depender de una dirección pública
        vista.LinkedResources.Add(new LinkedResource(new MemoryStream(Imagen()), MediaTypeNames.Image.Jpeg) { ContentId = Encabezado, TransferEncoding = TransferEncoding.Base64 });
        mensaje.AlternateViews.Add(vista);
        return mensaje;
    }

    public static string Texto(DatosCorreo d) => $"{d.Texto}\n\n{d.Boton}: {d.Enlace}\n\n{d.Vigencia}\n{d.Nota}";

    /// <summary>El mismo diseño en un archivo que se abre en el navegador (correo simulado).</summary>
    public static string Pagina(DatosCorreo d) => Html(d, "data:image/jpeg;base64," + Convert.ToBase64String(Imagen()));

    private static byte[] Imagen()
    {
        using var origen = typeof(PlantillaCorreo).Assembly.GetManifestResourceStream("correo-encabezado.jpg")!;
        using var copia = new MemoryStream();
        origen.CopyTo(copia);
        return copia.ToArray();
    }

    private static string Html(DatosCorreo d, string imagen)
    {
        string C(string texto) => WebUtility.HtmlEncode(texto);       // un nombre con < o & no puede alterar el correo
        return $"""
            <!DOCTYPE html>
            <html lang="es">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{C(d.Asunto)}</title></head>
            <body style="margin:0;padding:0;background:#EAEFF2;">
            <div style="display:none;max-height:0;overflow:hidden;">{C(d.Vigencia)}</div>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="#EAEFF2"><tr><td align="center" style="padding:24px 12px;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" bgcolor="#FFFFFF" style="max-width:600px;background:#FFFFFF;border-radius:16px;overflow:hidden;">
            <tr><td bgcolor="#101215" style="background:#101215;border-radius:16px 16px 0 0;{Letra}color:#FFFFFF;font-size:20px;"><img src="{imagen}" width="600" alt="RBG+ Sistema de Control de Asistencia" style="display:block;width:100%;max-width:600px;height:auto;border:0;border-radius:16px 16px 0 0;"></td></tr>
            <tr><td style="padding:32px 32px 8px;{Letra}color:#101215;">
            <p style="margin:0 0 8px;font-size:14px;line-height:20px;font-weight:bold;letter-spacing:2px;"><span style="color:#B81712;font-style:italic;font-weight:900;">///</span>&nbsp; CONTROL DE ASISTENCIA</p>
            <h1 style="margin:0 0 16px;font-size:32px;line-height:38px;font-weight:bold;">{C(d.Titulo)}</h1>
            <p style="margin:0 0 24px;font-size:16px;line-height:25px;">{C(d.Texto).Replace("\n\n", "<br><br>")}</p>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0"><tr><td align="center" bgcolor="#B81712" style="background:#B81712;border-radius:10px;">
            <a href="{C(d.Enlace)}" style="display:block;padding:16px 20px;{Letra}font-size:19px;line-height:24px;font-weight:bold;color:#FFFFFF;text-decoration:none;">{C(d.Boton)}&nbsp; &rarr;</a></td></tr></table>
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:24px 0 0;"><tr><td bgcolor="#F0F3F5" style="background:#F0F3F5;border-left:4px solid #B81712;padding:14px 16px;{Letra}font-size:15px;line-height:22px;color:#101215;">{C(d.Vigencia)}</td></tr></table>
            <p style="margin:24px 0 4px;font-size:14px;line-height:21px;color:#4B5260;">Si el botón no abre, copia esta dirección en tu navegador:</p>
            <p style="margin:0;font-size:14px;line-height:21px;word-break:break-all;"><a href="{C(d.Enlace)}" style="color:#B81712;">{C(d.Enlace)}</a></p>
            </td></tr>
            <tr><td style="padding:20px 32px 28px;{Letra}font-size:14px;line-height:21px;color:#4B5260;">
            <p style="margin:0;padding-top:18px;border-top:1px solid #D9DEE4;">{C(d.Nota)}</p>
            </td></tr></table>
            </td></tr></table>
            </body>
            </html>
            """;
    }
}

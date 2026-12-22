using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace SCA.Logica.Archivos;

/// <summary>
/// Dibuja el código QR y arma el archivo para imprimir (RF-03.02 y RNF-06): 300 dpi, código de 5 x 5 cm
/// y zona silenciosa de 4 módulos. El QR contiene solo el token; ningún texto del archivo lo muestra.
/// </summary>
public static class ImagenQR
{
    /// <summary>Imagen PNG del código, con su zona silenciosa.</summary>
    public static byte[] Png(string token, int pixelesPorModulo = 12)
    {
        using var generador = new QRCodeGenerator();
        using var codigo = generador.CreateQrCode(token, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(codigo).GetGraphic(pixelesPorModulo, drawQuietZones: true);
    }

    /// <summary>Tarjeta con el QR, nombres, apellidos, tipo, estado y fecha de generación. Nada más.</summary>
    public static byte[] Credencial(string token, string nombres, string apellidos, DateTime generado, string formato)
    {
        var documento = Document.Create(d => d.Page(pagina =>
        {
            pagina.Size(8, 11, Unit.Centimetre);
            pagina.Margin(0.6f, Unit.Centimetre);
            pagina.PageColor(Colors.White);
            pagina.DefaultTextStyle(t => t.FontSize(11).FontColor("#1B2A34"));
            pagina.Content().Column(c =>
            {
                c.Item().AlignCenter().Text("RBG Ingeniería y Mantenimiento").FontSize(9);
                c.Item().AlignCenter().Width(5.6f, Unit.Centimetre).Image(Png(token, 30));
                c.Item().AlignCenter().Text(nombres).Bold().FontSize(14);
                c.Item().AlignCenter().Text(apellidos).Bold().FontSize(14);
                c.Item().PaddingTop(4).AlignCenter().Text("Colaborador");
                c.Item().AlignCenter().Text("Estado: Activo");
                c.Item().AlignCenter().Text($"Generado: {generado:yyyy-MM-dd}");
            });
        }));
        return formato == "PDF" ? documento.GeneratePdf() : documento.GenerateImages(new ImageGenerationSettings { RasterDpi = 300, ImageFormat = ImageFormat.Png }).First();
    }
}

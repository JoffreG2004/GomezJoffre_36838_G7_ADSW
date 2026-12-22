using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SCA.Logica.Controles;

namespace SCA.Logica.Archivos;

/// <summary>Escribe el reporte de horas en XLSX o PDF con las siete columnas de ANX-FORMATO-REPORTE-HORAS.</summary>
public static class ExportadorReporte
{
    public static readonly string[] Columnas = { "Identificación", "Persona", "Tipo de personal", "Cargo", "Obra", "Horas para nómina", "Horas adicionales" };

    /// <summary>Tabla plana, sin celdas combinadas. Las horas son números con dos decimales. El periodo y los filtros van en otra hoja.</summary>
    public static byte[] Xlsx(Reporte r)
    {
        using var libro = new XLWorkbook();
        var ws = libro.Worksheets.Add("Reporte de horas");
        for (int c = 0; c < Columnas.Length; c++) ws.Cell(1, c + 1).Value = Columnas[c];
        for (int f = 0; f < r.Filas.Count; f++)
        {
            var fila = r.Filas[f];
            ws.Cell(f + 2, 1).Value = fila.Identificacion;
            ws.Cell(f + 2, 2).Value = fila.Persona;
            ws.Cell(f + 2, 3).Value = fila.TipoPersonal;
            ws.Cell(f + 2, 4).Value = fila.Cargo;
            ws.Cell(f + 2, 5).Value = fila.Obra;
            ws.Cell(f + 2, 6).Value = fila.HorasNomina;
            ws.Cell(f + 2, 7).Value = fila.HorasAdicionales;
        }
        ws.Range(1, 1, r.Filas.Count + 1, Columnas.Length).SetAutoFilter();
        int total = r.Filas.Count + 2;
        ws.Cell(total, 5).Value = "Total";
        ws.Cell(total, 6).Value = r.TotalNomina;
        ws.Cell(total, 7).Value = r.TotalAdicionales;
        ws.Range(2, 6, total, 7).Style.NumberFormat.Format = "0.00";
        ws.Row(1).Style.Font.Bold = true;
        ws.Row(total).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents();

        var datos = libro.Worksheets.Add("Datos del reporte");
        var pares = new (string, string)[] { ("Periodo", r.Periodo), ("Filtros", r.Filtros), ("Responsable", r.Responsable), ("Fecha de generación", $"{r.Generado:yyyy-MM-dd HH:mm}") };
        for (int f = 0; f < pares.Length; f++) { datos.Cell(f + 1, 1).Value = pares[f].Item1; datos.Cell(f + 1, 2).Value = pares[f].Item2; }
        datos.Column(1).Style.Font.Bold = true;
        datos.Columns().AdjustToContents();

        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }

    /// <summary>Periodo, filtros, responsable, fecha de generación, tabla, totales y número de página.</summary>
    public static byte[] Pdf(Reporte r) => Document.Create(d => d.Page(pagina =>
    {
        pagina.Size(PageSizes.A4.Landscape());
        pagina.Margin(1.5f, Unit.Centimetre);
        pagina.DefaultTextStyle(t => t.FontSize(10).FontColor("#1B2A34"));
        pagina.Header().Column(c =>
        {
            c.Item().Text("RBG Ingeniería y Mantenimiento").FontSize(10);
            c.Item().Text("Reporte de horas para nómina").Bold().FontSize(16);
            c.Item().Text($"Periodo: {r.Periodo}");
            c.Item().Text($"Filtros: {r.Filtros}");
            c.Item().PaddingBottom(10).Text($"Responsable: {r.Responsable}. Generado: {r.Generado:yyyy-MM-dd HH:mm}");
        });
        pagina.Content().Table(t =>
        {
            t.ColumnsDefinition(c => { foreach (int ancho in new[] { 3, 4, 3, 4, 5, 2, 2 }) c.RelativeColumn(ancho); });
            t.Header(h =>
            {
                for (int i = 0; i < Columnas.Length; i++)
                {
                    var celda = h.Cell().Background("#1B2A34").Padding(5);
                    (i > 4 ? celda.AlignRight() : celda).Text(Columnas[i]).Bold().FontColor(Colors.White);
                }
            });
            foreach (var f in r.Filas)
            {
                foreach (var texto in new[] { f.Identificacion, f.Persona, f.TipoPersonal, f.Cargo, f.Obra }) Celda().Text(texto);
                Celda().AlignRight().Text(f.HorasNomina.ToString("0.00", Reporte.Formato));
                Celda().AlignRight().Text(f.HorasAdicionales.ToString("0.00", Reporte.Formato));
            }
            t.Cell().ColumnSpan(5).Padding(5).AlignRight().Text("Total").Bold();
            t.Cell().Padding(5).AlignRight().Text(r.TotalNomina.ToString("0.00", Reporte.Formato)).Bold();
            t.Cell().Padding(5).AlignRight().Text(r.TotalAdicionales.ToString("0.00", Reporte.Formato)).Bold();

            IContainer Celda() => t.Cell().BorderBottom(0.5f).BorderColor("#C9D3DA").Padding(5);
        });
        pagina.Footer().AlignCenter().Text(t => { t.Span("Página "); t.CurrentPageNumber(); t.Span(" de "); t.TotalPages(); });
    })).GeneratePdf();
}

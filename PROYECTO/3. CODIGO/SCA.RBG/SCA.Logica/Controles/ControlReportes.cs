using ClosedXML.Excel;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>Una fila del reporte de horas.</summary>
public record FilaReporte(string IdPersonal, string Nombres, int Jornadas, double Horas);

/// <summary>CU-02 Generar reportes de horas por persona y exportarlos a Excel.</summary>
public class ControlReportes
{
    private readonly Servicio<MarcacionAsistencia> marcaciones;
    private readonly Servicio<PersonalObra> personal;

    public ControlReportes(Servicio<MarcacionAsistencia> marcaciones, Servicio<PersonalObra> personal)
    {
        this.marcaciones = marcaciones;
        this.personal = personal;
    }

    public Resultado<List<FilaReporte>> Generar(DateTime desde, DateTime hasta)
    {
        if (desde > hasta) return Resultado<List<FilaReporte>>.Error("La fecha inicial no puede ser mayor que la final.");

        var filas = new List<FilaReporte>();
        var delPeriodo = marcaciones.Filtrar(m => m.FechaHora.Date >= desde.Date && m.FechaHora.Date <= hasta.Date);

        foreach (var persona in personal.Listar())
        {
            var jornadas = delPeriodo.Where(m => m.IdPersonal == persona.Id).GroupBy(m => m.FechaHora.Date).ToList();
            double horas = jornadas.Sum(j => HorasDeJornada(j.ToList()));
            filas.Add(new FilaReporte(persona.Id, persona.Nombres, jornadas.Count, Math.Round(horas, 2)));
        }
        return Resultado<List<FilaReporte>>.Ok("Reporte generado.", filas);
    }

    // Horas = (Salida - Entrada) - (Fin de descanso - Inicio de descanso). Si falta la salida, la jornada no suma.
    private static double HorasDeJornada(List<MarcacionAsistencia> dia)
    {
        DateTime? Hora(string tipo) => dia.FirstOrDefault(m => m.Tipo == tipo)?.FechaHora;
        var entrada = Hora("Entrada");
        var salida = Hora("Salida");
        if (entrada == null || salida == null) return 0;
        var descanso = (Hora("Fin de descanso") - Hora("Inicio de descanso")) ?? TimeSpan.Zero;
        return ((salida.Value - entrada.Value) - descanso).TotalHours;
    }

    public byte[] ExportarExcel(List<FilaReporte> filas, DateTime desde, DateTime hasta)
    {
        using var libro = new XLWorkbook();
        var ws = libro.Worksheets.Add("Reporte de horas");
        ws.Cell(1, 1).Value = $"Reporte de horas del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}";
        ws.Cell(1, 1).Style.Font.Bold = true;
        string[] encabezado = { "Id", "Nombres", "Jornadas", "Horas" };
        for (int c = 0; c < encabezado.Length; c++) ws.Cell(3, c + 1).Value = encabezado[c];
        ws.Row(3).Style.Font.Bold = true;
        for (int f = 0; f < filas.Count; f++)
        {
            ws.Cell(f + 4, 1).Value = filas[f].IdPersonal;
            ws.Cell(f + 4, 2).Value = filas[f].Nombres;
            ws.Cell(f + 4, 3).Value = filas[f].Jornadas;
            ws.Cell(f + 4, 4).Value = filas[f].Horas;
        }
        ws.Columns().AdjustToContents();
        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }
}

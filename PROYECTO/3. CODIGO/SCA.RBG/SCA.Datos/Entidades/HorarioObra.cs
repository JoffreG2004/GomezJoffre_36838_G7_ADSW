namespace SCA.Datos.Entidades;

/// <summary>Una versión de un horario de la obra. Las 4 horas corresponden a las 4 marcaciones.</summary>
public class HorarioObra : IEntidad
{
    public string Id { get; set; } = "";                        // identifica esta versión
    public string IdHorario { get; set; } = "";                 // es el mismo en todas las versiones del horario
    public int Version { get; set; } = 1;
    public string IdObra { get; set; } = "";
    public string Dias { get; set; } = "";                      // Lunes,Martes,...
    public string HoraInicio { get; set; } = "";                // HH:mm
    public string HoraSalidaDescanso { get; set; } = "";
    public string HoraRegresoDescanso { get; set; } = "";
    public string HoraFin { get; set; } = "";
    public bool FinalizaDiaSiguiente { get; set; }
    public DateTime VigenteDesde { get; set; }
    public DateTime? VigenteHasta { get; set; }
    public string Motivo { get; set; } = "";
    public string IdResponsable { get; set; } = "";
}

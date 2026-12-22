namespace SCA.Datos.Entidades;

/// <summary>Una marcación de la jornada: Entrada, Inicio de descanso, Fin de descanso o Salida.</summary>
public class MarcacionAsistencia : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public string Tipo { get; set; } = "";
    public DateTime FechaHora { get; set; } = DateTime.Now;
    public string Modalidad { get; set; } = "QR";
    public int Puntos { get; set; }                             // parte gamificada
    public string Observacion { get; set; } = "";               // si se corrigió o agregó con una novedad aprobada (RF-07.02)
}

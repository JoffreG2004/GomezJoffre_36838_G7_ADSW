namespace SCA.Datos.Entidades;

/// <summary>Una marcación de la jornada: Entrada, Inicio de descanso, Fin de descanso o Salida (CU-01).</summary>
public class MarcacionAsistencia : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public string Tipo { get; set; } = "";
    public DateTime FechaHora { get; set; } = DateTime.Now;
    public string Modalidad { get; set; } = "QR";
    public int Puntos { get; set; }                             // parte gamificada
}

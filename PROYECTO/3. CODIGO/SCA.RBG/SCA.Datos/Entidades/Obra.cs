namespace SCA.Datos.Entidades;

/// <summary>Obra registrada por el Jefe de Logística (CU-05).</summary>
public class Obra : IEntidad
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Ubicacion { get; set; } = "";
    public string HoraEntrada { get; set; } = "07:00";          // horario vigente de entrada
    public string Estado { get; set; } = "Activa";              // Activa o Finalizada
}

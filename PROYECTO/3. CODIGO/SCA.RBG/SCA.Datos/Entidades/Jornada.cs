namespace SCA.Datos.Entidades;

/// <summary>
/// Jornada de una persona en una obra: se abre con la Entrada y se cierra con la Salida final.
/// Guarda la versión del horario y del perímetro que se aplicó, así los cambios posteriores no la alteran.
/// </summary>
public class Jornada : IEntidad
{
    public string Id { get; set; } = "";
    public string IdPersonal { get; set; } = "";
    public string IdObra { get; set; } = "";
    public string IdAsignacion { get; set; } = "";
    public string IdVersionHorario { get; set; } = "";
    public string IdConfiguracion { get; set; } = "";
    public DateTime Fecha { get; set; }                         // día en que empieza, aunque termine al día siguiente
    public string Estado { get; set; } = "";                    // En curso, En descanso, Reanudada, Cerrada o Cerrada incompleta

    // Componentes del cálculo, en minutos enteros (ANX-CALCULO-HORAS-NOMINA)
    public int MinutosAtraso { get; set; }
    public int DescuentoAtraso { get; set; }
    public int SalidaDescansoAnticipada { get; set; }
    public int RegresoTardio { get; set; }
    public int SalidaAnticipada { get; set; }
    public int? MinutosNomina { get; set; }                     // vacío mientras la jornada no esté completa

    // Horas adicionales: solo cuentan si el Gerente General las aprueba
    public int MinutosFueraHorario { get; set; }
    public string EstadoAdicionales { get; set; } = "";         // vacío, Pendiente, Aprobada o Rechazada
    public int MinutosAdicionales { get; set; }                 // minutos aprobados
    public string ObservacionAdicionales { get; set; } = "";
}

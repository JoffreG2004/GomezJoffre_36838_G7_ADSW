namespace SCA.Datos.Entidades;

/// <summary>Evento de la bitácora (RNF-15). Solo se agrega y se consulta: no se modifica ni se elimina.</summary>
public class EventoBitacora : IEntidad
{
    public string Id { get; set; } = "";
    public string FechaHora { get; set; } = "";                 // ISO 8601 con zona
    public string IdResponsable { get; set; } = "";             // cuenta que hizo la operación
    public string Responsable { get; set; } = "";               // su correo
    public string Titular { get; set; } = "";                   // persona, cuenta, rol u obra afectada
    public string Accion { get; set; } = "";                    // Módulo.Acción
    public string Resultado { get; set; } = "";                 // Correcto o Rechazado
    public string ValorAnterior { get; set; } = "";
    public string ValorNuevo { get; set; } = "";
    public string Detalle { get; set; } = "";                   // motivo, causa del rechazo o versión aplicada
}

using SCA.Logica.Servicios;

namespace SCA.Presentacion.Utilidades;

/// <summary>Mientras el sistema está encendido, revisa cada hora si ya existe el respaldo del día y, si falta, lo crea.</summary>
public class RespaldoDiario : BackgroundService
{
    private readonly Respaldo respaldo;
    private readonly ILogger<RespaldoDiario> registro;
    public RespaldoDiario(Respaldo respaldo, ILogger<RespaldoDiario> registro) { this.respaldo = respaldo; this.registro = registro; }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        await Task.Yield();
        while (!detener.IsCancellationRequested)
        {
            try { if (respaldo.CrearSiFalta() is { } ruta) registro.LogInformation("Respaldo creado: {Ruta}", ruta); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { registro.LogError(e, "No se pudo crear el respaldo diario"); }
            try { await Task.Delay(TimeSpan.FromHours(1), detener); } catch (OperationCanceledException) { return; }
        }
    }
}

using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>
/// Bitácora de operaciones críticas (RNF-15). Los demás controles la usan para registrar lo que hacen
/// y los intentos rechazados. No hay forma de modificar ni eliminar eventos.
/// </summary>
public class ControlBitacora
{
    public const string Correcto = "Correcto", Rechazado = "Rechazado";

    private readonly Almacen datos;
    public ControlBitacora(Almacen datos) => this.datos = datos;

    public void Registrar(Actor? actor, string accion, string titular, string detalle = "", IEnumerable<Cambio>? cambios = null, string resultado = Correcto)
    {
        var lista = cambios?.ToList() ?? new();
        datos.Bitacora.Agregar(new EventoBitacora
        {
            Id = Servicio<EventoBitacora>.NuevoId(),
            FechaHora = Reloj.Iso(Reloj.Ahora),
            IdResponsable = actor?.IdCuenta ?? "",
            Responsable = actor?.Correo ?? "Sistema",
            Titular = Recortar(titular, 300),
            Accion = accion,
            Resultado = resultado,
            ValorAnterior = string.Join("; ", lista.Select(c => $"{c.Campo}: {c.Anterior}")),
            ValorNuevo = string.Join("; ", lista.Select(c => $"{c.Campo}: {c.Nuevo}")),
            Detalle = Recortar(detalle, 1000)
        });
    }

    /// <summary>Los cambios de un evento, dato por dato. Solo quedan los datos que de verdad cambiaron.</summary>
    public static List<Cambio> CambiosDe(EventoBitacora e)
    {
        var antes = Separar(e.ValorAnterior);
        var despues = Separar(e.ValorNuevo);
        if (!antes.Select(a => a.Campo).SequenceEqual(despues.Select(d => d.Campo))) return new() { new Cambio("Datos", e.ValorAnterior, e.ValorNuevo) };
        return antes.Zip(despues, (a, d) => new Cambio(a.Campo, a.Valor, d.Valor)).Where(c => c.Anterior != c.Nuevo).ToList();
    }

    // "Nombres: Ana; Cargo: Albañil" → (Nombres, Ana), (Cargo, Albañil)
    private static List<(string Campo, string Valor)> Separar(string texto)
    {
        var partes = new List<(string Campo, string Valor)>();
        foreach (string parte in texto.Split("; ", StringSplitOptions.RemoveEmptyEntries))
        {
            int corte = parte.IndexOf(": ", StringComparison.Ordinal);
            if (corte < 0 && parte.EndsWith(':')) partes.Add((parte[..^1], ""));
            else if (corte > 0) partes.Add((parte[..corte], parte[(corte + 2)..]));
            else if (partes.Count > 0) partes[^1] = (partes[^1].Campo, partes[^1].Valor + "; " + parte);      // el valor tenía un punto y coma
        }
        return partes;
    }

    // El intento rechazado puede traer cualquier cosa: se quitan los caracteres que no se pueden guardar
    private static string Recortar(string texto, int maximo)
    {
        texto = string.Concat(texto.Where(c => !Validar.EsInvisible(c)));
        return texto.Length <= maximo ? texto : texto[..maximo];
    }

    /// <summary>Registra el intento rechazado y devuelve el error para la pantalla.</summary>
    public Resultado<T> Rechazar<T>(Actor? actor, string accion, string titular, string causa)
    {
        Registrar(actor, accion, titular, causa, null, Rechazado);
        return Resultado<T>.Error(causa);
    }

    /// <summary>Revisa el permiso del actor. Si no lo tiene, registra el intento y devuelve el error; si lo tiene, devuelve null.</summary>
    public Resultado<T>? SinPermiso<T>(Actor actor, string permiso) =>
        actor.Puede(permiso) ? null : Rechazar<T>(actor, permiso, "", "Tu rol no tiene permiso para esta operación.");

    public Resultado<List<EventoBitacora>> Consultar(Actor actor, DateTime? desde, DateTime? hasta, string? accion, string? texto, string? resultado)
    {
        if (SinPermiso<List<EventoBitacora>>(actor, Permisos.ConsultarBitacora) is { } error) return error;
        var errores = Validar.Errores(Validar.Periodo(desde, hasta), Validar.FiltroTexto("Módulo o acción", accion, 60), Validar.FiltroTexto("Persona o detalle", texto, 120),
            string.IsNullOrEmpty(resultado) ? null : Validar.Catalogo("Resultado", resultado, new[] { Correcto, Rechazado }));
        if (errores.Count > 0) return Resultado<List<EventoBitacora>>.Error(errores);
        var eventos = datos.Bitacora.Filtrar(e =>
                (desde == null || string.CompareOrdinal(e.FechaHora[..10], desde.Value.ToString("yyyy-MM-dd")) >= 0)
                && (hasta == null || string.CompareOrdinal(e.FechaHora[..10], hasta.Value.ToString("yyyy-MM-dd")) <= 0)
                && Validar.Contiene(e.Accion, accion)
                && (string.IsNullOrEmpty(resultado) || e.Resultado == resultado)
                && (Validar.Contiene(e.Responsable, texto) || Validar.Contiene(e.Titular, texto) || Validar.Contiene(e.Detalle, texto)))
            .AsEnumerable().Reverse().OrderByDescending(e => e.FechaHora).ToList();
        return Resultado<List<EventoBitacora>>.Ok("", eventos);
    }
}

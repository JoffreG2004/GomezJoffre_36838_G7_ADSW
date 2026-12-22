using SCA.Datos.Entidades;

namespace SCA.Logica;

/// <summary>
/// Cálculo de una jornada en minutos enteros (ANX-CALCULO-HORAS-NOMINA). No lee ni guarda datos: solo calcula.
/// </summary>
public static class CalculoHoras
{
    /// <summary>Atraso de 0 a 9 minutos: sin descuento. Desde 10 minutos: bloques de 60 (10–60 = 60; 61–120 = 120).</summary>
    public static int DescuentoPorAtraso(int minutos) => minutos < 10 ? 0 : (minutos + 59) / 60 * 60;

    /// <summary>Minutos enteros entre dos horas, sin contar los segundos. Cero si la segunda no es posterior.</summary>
    public static int Minutos(DateTime desde, DateTime hasta) => Math.Max(0, (int)(SinSegundos(hasta) - SinSegundos(desde)).TotalMinutes);

    private static DateTime SinSegundos(DateTime f) => new(f.Year, f.Month, f.Day, f.Hour, f.Minute, 0);

    /// <summary>Llena los componentes del cálculo en la jornada, con las marcaciones que ya existan.</summary>
    public static void Aplicar(Jornada j, Turno t, Dictionary<string, MarcacionAsistencia> marcas)
    {
        DateTime? entrada = Hora(Catalogos.Entrada), salidaDescanso = Hora(Catalogos.SalidaDescanso), regreso = Hora(Catalogos.RegresoDescanso), salida = Hora(Catalogos.SalidaFinal);
        DateTime? Hora(string tipo) => marcas.TryGetValue(tipo, out var m) ? m.FechaHora : null;

        j.MinutosAtraso = entrada == null ? 0 : Minutos(t.Inicio, entrada.Value);
        j.DescuentoAtraso = DescuentoPorAtraso(j.MinutosAtraso);
        j.SalidaDescansoAnticipada = salidaDescanso == null ? 0 : Minutos(salidaDescanso.Value, t.SalidaDescanso);
        j.RegresoTardio = regreso == null ? 0 : Minutos(t.RegresoDescanso, regreso.Value);
        j.SalidaAnticipada = salida == null ? 0 : Minutos(salida.Value, t.Fin);

        bool completa = entrada != null && salidaDescanso != null && regreso != null && salida != null;
        j.MinutosNomina = completa ? MinutosReconocidos(j, t) : null;

        // Los minutos fuera del horario no cuentan hasta que el Gerente General los apruebe
        int fuera = (entrada == null ? 0 : Minutos(entrada.Value, t.Inicio)) + (salida == null ? 0 : Minutos(t.Fin, salida.Value));
        if (!completa || fuera == 0) { j.MinutosFueraHorario = completa ? 0 : fuera; j.EstadoAdicionales = ""; j.MinutosAdicionales = 0; }
        else if (fuera != j.MinutosFueraHorario || j.EstadoAdicionales == "") { j.MinutosFueraHorario = fuera; j.EstadoAdicionales = "Pendiente"; j.MinutosAdicionales = 0; }
    }

    /// <summary>
    /// Recorre la jornada programada minuto por minuto y cuenta los que no caen en ningún descuento.
    /// Así un minuto que está en dos descuentos (por ejemplo, atraso y salida anticipada) se descuenta una sola vez.
    /// </summary>
    private static int MinutosReconocidos(Jornada j, Turno t)
    {
        int reconocidos = 0;
        for (var m = t.Inicio; m < t.Fin; m = m.AddMinutes(1))
        {
            bool descanso = m >= t.SalidaDescanso && m < t.RegresoDescanso;                                   // siempre se excluye completo
            bool atraso = m < t.Inicio.AddMinutes(j.DescuentoAtraso);
            bool salioAntesAlDescanso = m >= t.SalidaDescanso.AddMinutes(-j.SalidaDescansoAnticipada) && m < t.SalidaDescanso;
            bool regresoTarde = m >= t.RegresoDescanso && m < t.RegresoDescanso.AddMinutes(j.RegresoTardio);
            bool salioAntes = m >= t.Fin.AddMinutes(-j.SalidaAnticipada);
            if (!descanso && !atraso && !salioAntesAlDescanso && !regresoTarde && !salioAntes) reconocidos++;
        }
        return reconocidos;
    }
}

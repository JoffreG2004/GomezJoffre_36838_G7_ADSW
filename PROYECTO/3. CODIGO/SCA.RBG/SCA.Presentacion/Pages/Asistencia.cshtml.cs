using Microsoft.AspNetCore.Mvc;
using SCA.Datos.Entidades;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Logica.Observador;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// Registrar asistencia. A la izquierda la credencial con el QR del colaborador
/// y a la derecha el celular del supervisor con el resultado de la marcación.
/// </summary>
public class AsistenciaModel : PaginaBase
{
    public AsistenciaModel(FachadaSCA fachada) : base(fachada) { }

    public List<PersonalObra> Colaboradores { get; private set; } = new();
    public PersonalObra? Colaborador { get; private set; }
    public CodigoQR? QR { get; private set; }
    public string? SvgQR { get; private set; }
    public List<MarcacionAsistencia> Hoy { get; private set; } = new();
    public int PuntosTotales { get; private set; }
    public string Nivel { get; private set; } = "";
    public int UltimoCheckIn { get; private set; }
    public List<EventoCheckIn> CheckIns { get; private set; } = new();
    public int Registrados { get; private set; }
    public int NoRegistrados { get; private set; }
    public bool DesdeCelular { get; private set; }

    [TempData] public string? Res { get; set; }          // "ok" o "bad"
    [TempData] public string? ResTitulo { get; set; }
    [TempData] public string? ResDetalle { get; set; }
    [TempData] public int ResPuntos { get; set; }

    public IActionResult OnGet(string? colaborador, string? token, bool celular = false)
    {
        // Se abrió desde el celular al escanear el QR: se registra y se recarga para no repetir la marcación.
        if (!string.IsNullOrEmpty(token))
        {
            var personaQR = Registrar(token);
            return RedirectToPage(new { colaborador = personaQR, celular = true });
        }

        DesdeCelular = celular;
        if (celular) ViewData["Solo"] = "solo";

        Colaboradores = fachada.ListarPersonal().Where(p => p.TipoPersonal == "Colaborador" && fachada.QRActivo(p.Id) != null).ToList();
        Colaborador = Colaboradores.FirstOrDefault(p => p.Id == colaborador) ?? Colaboradores.FirstOrDefault();
        if (Colaborador != null)
        {
            QR = fachada.QRActivo(Colaborador.Id);
            SvgQR = GeneradorQR.Svg(GeneradorQR.EnlaceAsistencia(Request, QR!.Token));
            Hoy = fachada.MarcacionesDeHoy(Colaborador.Id);
            PuntosTotales = fachada.ConsultarHistorial(Colaborador.Id, null).Sum(m => m.Puntos);
            Nivel = ControlHistorial.Nivel(PuntosTotales);
        }
        UltimoCheckIn = fachada.UltimoCheckIn();
        CheckIns = fachada.UltimosCheckIn();
        (Registrados, NoRegistrados) = fachada.ResumenCheckInDeHoy();
        return Page();
    }

    /// <summary>Botón "Escanear QR" de la computadora: simula al supervisor escaneando la credencial.</summary>
    public IActionResult OnPostEscanear(string token, string colaborador)
    {
        Registrar(token);
        return RedirectToPage(new { colaborador });
    }

    /// <summary>Modalidad Supervisor: registra la marcación de un colaborador de su obra sin escanear el QR.</summary>
    public IActionResult OnPostPorSupervisor(string idColaborador)
    {
        Mostrar(fachada.RegistrarPorSupervisor(IdPersonalSesion, idColaborador));
        return RedirectToPage(new { colaborador = idColaborador });
    }

    // Colaboradores de la obra del Supervisor que inició sesión (vacío si no es Supervisor)
    public List<PersonalObra> ColaboradoresDeMiObra()
    {
        var obra = fachada.ObraVigenteDe(IdPersonalSesion);
        if (IdRolSesion != Permisos.Supervisor || obra == null) return new();
        return fachada.ListarPersonal()
            .Where(p => p.TipoPersonal == "Colaborador" && p.Estado == "Activo" && fachada.ObraVigenteDe(p.Id)?.Id == obra.Id)
            .ToList();
    }

    private string? Registrar(string token)
    {
        var r = fachada.RegistrarAsistencia(token);
        Mostrar(r);
        return r.Dato?.IdPersonal ?? fachada.ListarQR().FirstOrDefault(q => q.Token == token)?.IdPersonal;
    }

    private void Mostrar(SCA.Logica.Resultado<MarcacionAsistencia> r)
    {
        Res = r.Exito ? "ok" : "bad";
        ResTitulo = r.Exito ? "Marcación aprobada" : "Marcación rechazada";
        ResDetalle = r.Mensaje;
        ResPuntos = r.Dato?.Puntos ?? 0;
    }
}

using Microsoft.AspNetCore.Mvc;
using SCA.Logica;
using SCA.Logica.Archivos;
using SCA.Logica.Controles;
using SCA.Logica.Fachada;
using SCA.Presentacion.Utilidades;

namespace SCA.Presentacion.Pages;

/// <summary>
/// CU-08 Usuarios. Primero se busca; a la izquierda salen los resultados, de 10 en 10, y a la derecha la ficha de la cuenta elegida.
/// Crear (RF-08.01), asignar rol (RF-08.02), actualizar (RF-08.05), desactivar (RF-08.06), reactivar (RF-08.07) y consultar (RF-08.10) cuentas.
/// </summary>
public class UsuariosModel : PaginaBase
{
    public const int PorPagina = 10;

    public UsuariosModel(FachadaSCA fachada) : base(fachada) { }
    protected override string[] Requiere => new[] { Permisos.ConsultarUsuarios };

    /// <summary>Nombre o correo: si lo escrito tiene algo que un nombre no lleva (@, punto o números), se busca como correo.</summary>
    [FromQuery] public string? Buscar { get; set; }
    [FromQuery] public string? IdRol { get; set; }
    [FromQuery] public string? TipoTitular { get; set; }
    [FromQuery] public string? Estado { get; set; }
    [FromQuery] public bool SinRol { get; set; }
    [FromQuery] public bool Todas { get; set; }
    [FromQuery] public int Pagina { get; set; } = 1;
    [FromQuery] public string? Cuenta { get; set; }
    [FromQuery] public bool Editar { get; set; }
    [FromQuery] public bool Crear { get; set; }

    public List<DetalleRol> Roles { get; private set; } = new();

    /// <summary>Resultados de la página actual y cuántos hay en total. Sin una búsqueda no se lista a nadie.</summary>
    public List<DetalleUsuario> Lista { get; private set; } = new();
    public int Total { get; private set; }
    public int Paginas => (Total + PorPagina - 1) / PorPagina;
    public bool Busco => Todas || SinRol || new[] { Buscar, IdRol, TipoTitular, Estado }.Any(x => !string.IsNullOrWhiteSpace(x));

    public int CuantasTodas { get; private set; }
    public int CuantasPendientes { get; private set; }
    public int CuantasSinRol { get; private set; }

    /// <summary>Cuenta que se muestra en la ficha y, si es personal de obra, sus datos de Personal.</summary>
    public DetalleUsuario? Ficha { get; private set; }
    public DetallePersona? Persona { get; private set; }

    protected override void Cargar()
    {
        Roles = fachada.ConsultarRoles(Actor).Dato ?? new();
        var cuentas = fachada.ConsultarUsuarios(Actor).Dato ?? new();
        CuantasTodas = cuentas.Count;
        CuantasPendientes = cuentas.Count(u => u.Cuenta.Estado == Catalogos.CuentaPendiente);
        CuantasSinRol = cuentas.Count(FaltaRol);

        if (Busco)
        {
            bool esCorreo = (Buscar ?? "").Any(c => c is '@' or '.' or '_' or '+' || char.IsDigit(c));
            var r = fachada.ConsultarUsuarios(Actor, esCorreo ? null : Buscar, esCorreo ? Buscar : null, IdRol, TipoTitular, Estado);
            if (!r.Exito) Error ??= r.Mensaje;
            var encontradas = (r.Dato ?? new()).Where(u => !SinRol || FaltaRol(u)).ToList();
            Total = encontradas.Count;
            Pagina = Math.Clamp(Pagina, 1, Math.Max(1, Paginas));
            Lista = encontradas.Skip((Pagina - 1) * PorPagina).Take(PorPagina).ToList();
            if (Total == 1 && !Crear) Cuenta ??= encontradas[0].Cuenta.Id;      // un solo resultado se abre directo
        }

        Ficha = cuentas.FirstOrDefault(u => u.Cuenta.Id == Cuenta);
        if (Ficha is { Cuenta.IdPersonal: not "" } f && Actor.Puede(Permisos.VerPersonal))
            Persona = fachada.ConsultarPersonal(Actor, f.Titular).Dato?.FirstOrDefault(p => p.Persona.Id == f.Cuenta.IdPersonal);
    }

    private static bool FaltaRol(DetalleUsuario u) => u.Cuenta.IdRol == "" && u.Cuenta.Estado != Catalogos.CuentaInactiva;

    /// <summary>Roles que puede recibir la cuenta: activos, con permisos y compatibles con su tipo de titular (RF-08.02).</summary>
    public List<DetalleRol> RolesPara(DetalleUsuario u) => Roles.Where(r => r.Rol.Estado == "Activo" && r.Rol.Id != u.Cuenta.IdRol && r.Permisos.Count > 0
        && Permisos.Incompatibles(r.Rol.Permisos, u.TipoTitular).Count == 0).ToList();

    /// <summary>Dirección que conserva la búsqueda y abre una cuenta.</summary>
    public string Enlace(string? cuenta = null, int? pagina = null, bool editar = false) => Url.Page("/Usuarios", new
    {
        buscar = Buscar, idRol = IdRol, tipoTitular = TipoTitular, estado = Estado, sinRol = SinRol ? "true" : null, todas = Todas ? "true" : null,
        pagina = (pagina ?? Pagina) > 1 ? (pagina ?? Pagina).ToString() : null, cuenta, editar = editar ? "true" : null, handler = ""
    })!;

    /// <summary>Dirección de un formulario de la ficha: la misma cuenta y búsqueda, con la operación que ejecuta.</summary>
    public string Accion(string operacion, bool editar = false)
    {
        string enlace = Enlace(Cuenta, editar: editar);
        return enlace + (enlace.Contains('?') ? "&" : "?") + "handler=" + operacion;
    }

    private IActionResult EnFicha<T>(Resultado<T> r) => Terminar(r, Enlace(Cuenta));

    public IActionResult OnPostRegistrar(DatosUsuario d)
    {
        var r = fachada.RegistrarUsuario(Actor, d, UrlBase);
        Crear = true;
        return Terminar(r, "/Usuarios?cuenta=" + r.Dato?.Id);
    }
    public IActionResult OnPostRol(string? idRol, List<string>? cuentas, bool confirmado) => EnFicha(fachada.AsignarRol(Actor, idRol ?? "", cuentas ?? new(), confirmado));
    public IActionResult OnPostActualizar(DatosUsuario d, bool confirmado) => EnFicha(fachada.ActualizarUsuario(Actor, Cuenta ?? "", d, confirmado));
    public IActionResult OnPostFoto(IFormFile? foto)
    {
        if (foto?.Length > ArchivoEvidencias.MaximoFoto) return EnFicha(Resultado<object>.Error("Foto: supera el máximo de 2 MB."));
        using var memoria = new MemoryStream();
        foto?.CopyTo(memoria);
        return EnFicha(fachada.GuardarFoto(Actor, Cuenta ?? "", memoria.ToArray()));
    }
    public IActionResult OnPostQuitarFoto() => EnFicha(fachada.QuitarFoto(Actor, Cuenta ?? ""));
    public IActionResult OnPostReenviar() => EnFicha(fachada.ReenviarActivacion(Actor, Cuenta ?? "", UrlBase));
    public IActionResult OnPostDesactivar(string? motivo) => EnFicha(fachada.DesactivarUsuario(Actor, Cuenta ?? "", motivo));
    public IActionResult OnPostReactivar(string? motivo) => EnFicha(fachada.ReactivarUsuario(Actor, Cuenta ?? "", motivo));
    public IActionResult OnPostDesbloquear() => EnFicha(fachada.DesbloquearUsuario(Actor, Cuenta ?? ""));
}

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SCA.Datos;
using SCA.Datos.Entidades;
using SCA.Logica.Servicios;

namespace SCA.Logica.Controles;

/// <summary>CU-06 Acceder al Sistema: inicio de sesión, activación, cambio y recuperación de contraseña.</summary>
public class ControlAcceso
{
    public const int IntentosMaximos = 5, MinutosBloqueo = 15, HorasActivacion = 24, MinutosRecuperacion = 30, SolicitudesPorHora = 3;
    private const string AccionRecuperar = "Acceso.SolicitarRecuperacion";
    // El mensaje es el mismo en todos los casos: no dice si falló el correo, la contraseña, el estado, el rol o si hay un bloqueo
    public const string ErrorAcceso = "No se pudo iniciar sesión. Revisa tu correo y tu contraseña. Después de 5 intentos fallidos el acceso se bloquea 15 minutos.";
    public const string RespuestaRecuperacion = "Si el correo está registrado, recibirás un enlace para restablecer tu contraseña. Vence en 30 minutos. Se permiten 3 solicitudes por hora.";

    private static readonly string claveFalsa = ClaveSegura.Cifrar("ninguna");
    private readonly Almacen datos;
    private readonly ControlBitacora bitacora;
    private readonly BuzonCorreo buzon;

    public ControlAcceso(Almacen datos, ControlBitacora bitacora, BuzonCorreo buzon)
    {
        this.datos = datos;
        this.bitacora = bitacora;
        this.buzon = buzon;
    }

    // ---------------- RF-06.01 Iniciar sesión ----------------
    public Resultado<CuentaUsuario> IniciarSesion(string? correo, string? clave)
    {
        const string accion = "Acceso.IniciarSesion";
        string c = Validar.NormalizarCorreo(correo);
        CuentaUsuario? Buscar() => Validar.Correo(c) == null ? datos.Usuarios.Filtrar(u => u.Correo == c).FirstOrDefault() : null;

        // Argon2id es lento a propósito: se calcula antes del candado para que otros puedan trabajar mientras tanto.
        // Se calcula siempre, exista o no la cuenta, para que el tiempo de respuesta no la delate
        string revisada = Buscar()?.ClaveHash ?? "";
        bool coincide = ClaveSegura.Coincide(clave ?? "", revisada != "" ? revisada : claveFalsa) && revisada != "";
        lock (datos.Candado)
        {
            var cuenta = Buscar();
            if (cuenta?.ClaveHash != revisada) coincide = false;      // cambió la contraseña mientras se revisaba
            if (cuenta == null) return Negar("Correo no registrado.");
            if (cuenta.BloqueadaHasta > Reloj.Ahora) return Negar($"Cuenta bloqueada hasta {cuenta.BloqueadaHasta:HH:mm}.");
            if (!coincide)
            {
                cuenta.IntentosFallidos = (cuenta.BloqueadaHasta != null ? 0 : cuenta.IntentosFallidos) + 1;       // después de un bloqueo se vuelve a contar
                cuenta.BloqueadaHasta = cuenta.IntentosFallidos >= IntentosMaximos ? Reloj.Ahora.AddMinutes(MinutosBloqueo) : null;
                datos.Usuarios.Actualizar(cuenta);
                return Negar($"Contraseña incorrecta, intento {cuenta.IntentosFallidos}.{(cuenta.BloqueadaHasta != null ? $" Bloqueo de {MinutosBloqueo} minutos." : "")}");
            }
            if (CrearActor(cuenta.Id) is not { } actor) return Negar("La cuenta no está Activa o no tiene un rol Activo y compatible.");

            if (cuenta.IntentosFallidos > 0 || cuenta.BloqueadaHasta != null)
            {
                cuenta.IntentosFallidos = 0;
                cuenta.BloqueadaHasta = null;
                datos.Usuarios.Actualizar(cuenta);
            }
            bitacora.Registrar(actor, accion, datos.TitularDe(cuenta), "Inicio de sesión.");
            return Resultado<CuentaUsuario>.Ok($"Bienvenido, {datos.TitularDe(cuenta)}.", cuenta);

            Resultado<CuentaUsuario> Negar(string causa)
            {
                bitacora.Registrar(null, accion, c.Length <= 254 ? c : c[..254], causa, null, ControlBitacora.Rechazado);
                return Resultado<CuentaUsuario>.Error(ErrorAcceso);
            }
        }
    }

    /// <summary>
    /// Actor de una sesión, con los permisos que su rol tiene en este momento. Null si la cuenta ya no puede entrar.
    /// </summary>
    public Actor? CrearActor(string? idCuenta)
    {
        var cuenta = datos.Usuarios.Buscar(idCuenta);
        if (cuenta?.Estado != Catalogos.CuentaActiva || datos.RolActivo(cuenta) is not { } rol) return null;
        string tipo = datos.TipoTitular(cuenta);
        if (cuenta.IdPersonal != "" && datos.Personal.Buscar(cuenta.IdPersonal)?.Estado != "Activo") return null;
        return Permisos.Incompatibles(rol.Permisos, tipo).Count > 0 ? null : new Actor(cuenta.Id, cuenta.Correo, cuenta.IdPersonal, tipo, rol.Permisos);
    }

    /// <summary>
    /// Sello de la sesión. Si cambia la contraseña, el rol, sus permisos o el estado, el sello deja de coincidir y la sesión se cierra (RNF-20).
    /// </summary>
    public string SelloSesion(string? idCuenta)
    {
        var cuenta = datos.Usuarios.Buscar(idCuenta);
        if (cuenta == null || CrearActor(idCuenta) == null) return "";
        var rol = datos.RolActivo(cuenta)!;
        return $"{cuenta.VersionSesion}|{rol.Id}|{Resumen(rol.Permisos)}";
    }

    // ---------------- RF-06.02 Activar cuenta ----------------

    /// <summary>En la base se guarda el resumen SHA-256 del token, no el token: quien vea la base no puede usar los enlaces.</summary>
    private static string Resumen(string texto) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto))).ToLowerInvariant();

    /// <summary>Cuenta a la que pertenece un enlace vigente, o null si el token no es válido, ya se usó o venció.</summary>
    public CuentaUsuario? BuscarPorToken(string? token)
    {
        if (!Regex.IsMatch(token ?? "", "^[0-9a-f]{64}$")) return null;
        string resumen = Resumen(token!);
        var cuenta = datos.Usuarios.Filtrar(u => u.Token == resumen).FirstOrDefault();
        return cuenta?.TokenVence >= Reloj.Ahora ? cuenta : null;
    }

    public Resultado<CuentaUsuario> DefinirClave(string? token, string? nueva, string? confirmacion)
    {
        lock (datos.Candado)
        {
            var cuenta = BuscarPorToken(token);
            if (cuenta == null || cuenta.Estado == Catalogos.CuentaInactiva) return Resultado<CuentaUsuario>.Error("El enlace no es válido, ya se usó o venció. Solicita uno nuevo.");
            bool activacion = cuenta.Estado == Catalogos.CuentaPendiente;
            if (activacion && (datos.RolActivo(cuenta) is not { } rol || Permisos.Incompatibles(rol.Permisos, datos.TipoTitular(cuenta)).Count > 0))
                return Resultado<CuentaUsuario>.Error("Tu cuenta todavía no tiene un rol Activo. Pide al Gerente General que lo asigne en Usuarios y vuelve a abrir este enlace.");
            if (Validar.Clave(nueva, confirmacion) is { } falta) return Resultado<CuentaUsuario>.Error(falta);

            cuenta.ClaveHash = ClaveSegura.Cifrar(nueva!);
            ControlUsuarios.CerrarAccesos(cuenta);
            cuenta.IntentosFallidos = 0;
            cuenta.BloqueadaHasta = null;
            string antes = cuenta.Estado;
            cuenta.Estado = Catalogos.CuentaActiva;
            datos.Usuarios.Actualizar(cuenta);
            bitacora.Registrar(null, activacion ? "Acceso.ActivarCuenta" : "Acceso.RestablecerContrasena", datos.TitularDe(cuenta), "Con enlace de un solo uso.", activacion ? new[] { new Cambio("Estado", antes, cuenta.Estado) } : null);
            return Resultado<CuentaUsuario>.Ok(activacion ? "Cuenta activada. Ya puedes iniciar sesión." : "Contraseña restablecida. Las sesiones anteriores se cerraron.", cuenta);
        }
    }

    // ---------------- RF-06.03 Cambiar contraseña ----------------
    public Resultado<bool> CambiarClave(Actor actor, string? actual, string? nueva, string? confirmacion)
    {
        lock (datos.Candado)
        {
            var cuenta = datos.Usuarios.Buscar(actor.IdCuenta)!;
            if (!ClaveSegura.Coincide(actual ?? "", cuenta.ClaveHash)) return bitacora.Rechazar<bool>(actor, "Acceso.CambiarContrasena", datos.TitularDe(cuenta), "Contraseña actual: no es correcta.");
            if (Validar.Clave(nueva, confirmacion) is { } falta) return Resultado<bool>.Error(falta);
            if (nueva == actual) return Resultado<bool>.Error("Nueva contraseña: debe ser distinta de la actual.");
            cuenta.ClaveHash = ClaveSegura.Cifrar(nueva!);
            ControlUsuarios.CerrarAccesos(cuenta);
            datos.Usuarios.Actualizar(cuenta);
            bitacora.Registrar(actor, "Acceso.CambiarContrasena", datos.TitularDe(cuenta), "Se cerraron las demás sesiones.");
            return Resultado<bool>.Ok("Contraseña cambiada. Las demás sesiones se cerraron.", true);
        }
    }

    // ---------------- RF-06.04 Recuperar contraseña ----------------
    public Resultado<bool> SolicitarRecuperacion(string? correo, string urlBase)
    {
        string c = Validar.NormalizarCorreo(correo);
        if (Validar.Correo(c) is { } falta) return Resultado<bool>.Error(falta);
        CuentaUsuario? cuenta;
        string token = "";
        lock (datos.Candado)
        {
            cuenta = datos.Usuarios.Filtrar(u => u.Correo == c && u.Estado == Catalogos.CuentaActiva).FirstOrDefault();
            if (cuenta != null)
            {
                string limite = Reloj.Iso(Reloj.Ahora.AddMinutes(-60)), titular = datos.TitularDe(cuenta);
                int recientes = datos.Bitacora.Filtrar(e => e.Accion == AccionRecuperar && e.Responsable == c && e.Resultado == ControlBitacora.Correcto && string.CompareOrdinal(e.FechaHora, limite) > 0).Count;
                var solicitante = new Actor(cuenta.Id, c, cuenta.IdPersonal, "", "");
                if (recientes >= SolicitudesPorHora)
                {
                    bitacora.Registrar(solicitante, AccionRecuperar, titular, "Límite de 3 solicitudes en 60 minutos.", null, ControlBitacora.Rechazado);
                    return Resultado<bool>.Ok(RespuestaRecuperacion, true);
                }
                token = NuevoEnlace(cuenta, TimeSpan.FromMinutes(MinutosRecuperacion));
                datos.Usuarios.Actualizar(cuenta);
                bitacora.Registrar(solicitante, AccionRecuperar, titular, "Enlace de 30 minutos.");
            }
        }
        if (cuenta != null)
        {
            void Enviar() => buzon.Enviar(c, new DatosCorreo("Restablecer contraseña - SCA RBG", "Restablece tu contraseña",
                "Recibimos una solicitud para cambiar la contraseña de tu cuenta. Pulsa el botón para crear una nueva.",
                "Crear nueva contraseña", $"{urlBase}/CrearClave?token={token}",
                "El enlace vence en 30 minutos y sirve una sola vez.", "Si no lo solicitaste, ignora este mensaje: tu contraseña no cambia."));
            // Por Gmail tarda unos segundos: se envía aparte para que la espera no revele que la cuenta existe
            if (buzon.EnvioReal) Task.Run(Enviar); else Enviar();
        }
        return Resultado<bool>.Ok(RespuestaRecuperacion, true);
    }

    /// <summary>Genera un token de un solo uso para la cuenta. El anterior deja de servir.</summary>
    private static string NuevoEnlace(CuentaUsuario cuenta, TimeSpan vigencia)
    {
        string token = ClaveSegura.NuevoToken();
        cuenta.Token = Resumen(token);
        cuenta.TokenVence = Reloj.Ahora + vigencia;
        return token;
    }

    /// <summary>Envía el enlace de activación de 24 horas. Lo usan el registro y el reenvío de cuentas (RF-08.01).</summary>
    public bool EnviarActivacion(CuentaUsuario cuenta, string urlBase)
    {
        string token;
        lock (datos.Candado)
        {
            token = NuevoEnlace(cuenta, TimeSpan.FromHours(HorasActivacion));
            datos.Usuarios.Actualizar(cuenta);
        }
        return buzon.Enviar(cuenta.Correo, new DatosCorreo("Activa tu cuenta - SCA RBG", "Activa tu cuenta",
            $"Hola, {datos.TitularDe(cuenta)}.\n\nYa tienes una cuenta en el Sistema de Control de Asistencia. Pulsa el botón para crear tu contraseña y activarla.",
            "Activar mi cuenta", $"{urlBase}/CrearClave?token={token}",
            "El enlace vence en 24 horas y sirve una sola vez.", "Si no esperabas este correo, ignora este mensaje."));
    }

    // ---------------- Inicialización (ANX-SEGURIDAD) ----------------

    /// <summary>
    /// Procedimiento de un solo uso: si no hay ninguna cuenta, crea el rol administrativo inicial y la primera cuenta,
    /// Pendiente de activación. Cuando ya existe una cuenta no hace nada.
    /// </summary>
    public bool Inicializar(string? correo, string urlBase)
    {
        string c = Validar.NormalizarCorreo(correo);
        if (datos.Usuarios.Listar().Count > 0 || Validar.Correo(c) != null || !buzon.DominioAutorizado(c)) return false;
        var rol = new Rol { Id = Servicio<Rol>.NuevoId(), Nombre = "Administrador inicial", Descripcion = "Rol de la instalación con los permisos administrativos mínimos.", FechaCreacion = Reloj.Ahora,
            Permisos = string.Join(",", Permisos.Administracion.Concat(new[] { Permisos.ConsultarUsuarios, Permisos.ConsultarRoles })) };
        var cuenta = new CuentaUsuario { Id = Servicio<CuentaUsuario>.NuevoId(), Correo = c, Estado = Catalogos.CuentaPendiente, IdRol = rol.Id, Nombres = "Administrador", Apellidos = "inicial" };
        datos.Roles.Agregar(rol);
        datos.Usuarios.Agregar(cuenta);
        bitacora.Registrar(null, "Acceso.Inicializar", c, "Primera cuenta y rol administrativo inicial.");
        return EnviarActivacion(cuenta, urlBase);
    }
}

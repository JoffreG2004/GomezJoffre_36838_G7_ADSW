using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace SCA.Presentacion.Utilidades;

/// <summary>Dirección de la computadora en la red y certificado HTTPS para que un celular de la misma red pueda entrar.</summary>
public static class RedLocal
{
    // Adaptadores que no son la red wifi/cable real (VPN, máquinas virtuales, WSL): el celular no llega por ellos.
    private static readonly string[] Virtuales = { "vpn", "virtual", "vmware", "vethernet", "hyper-v", "radmin", "tailscale", "zerotier", "hamachi" };

    private static readonly object candado = new();
    private static (string? Ip, X509Certificate2 Certificado)? actual;

    /// <summary>Puerto HTTPS por el que entran los celulares. Lo fija Program.cs.</summary>
    public static int Puerto { get; set; } = 5443;

    /// <summary>Dirección para otros equipos de la red. Se calcula en cada pedido: si la computadora cambia de wifi, cambia sola.</summary>
    public static string? Direccion() => Ip() is { } ip ? $"https://{ip}:{Puerto}" : null;

    /// <summary>true si la página se abrió en la misma computadora donde corre el sistema, no en otro equipo de la red.</summary>
    public static bool EsEstaComputadora(HttpContext contexto) =>
        contexto.Connection.RemoteIpAddress is { } origen && (IPAddress.IsLoopback(origen) || origen.Equals(contexto.Connection.LocalIpAddress));

    /// <summary>IP de la computadora en la red: primero el wifi, luego un cable con puerta de enlace; nunca un adaptador virtual.</summary>
    public static string? Ip() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Where(n => !Virtuales.Any(v => (n.Name + " " + n.Description).Contains(v, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
            .ThenByDescending(n => n.GetIPProperties().GatewayAddresses.Any())
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)?.ToString();

    /// <summary>
    /// Certificado propio, creado al arrancar y otra vez si cambia la red. Cifra la comunicación en la red local; como no lo firma una entidad
    /// reconocida, el navegador muestra un aviso la primera vez. En un servidor real se usa el certificado del dominio.
    /// </summary>
    public static X509Certificate2 Certificado()
    {
        string? ip = Ip();
        lock (candado)
        {
            if (actual is null || actual.Value.Ip != ip) actual = (ip, Crear(ip));
            return actual.Value.Certificado;
        }
    }

    private static X509Certificate2 Crear(string? ip)
    {
        using var clave = RSA.Create(2048);
        var pedido = new CertificateRequest("CN=SCA RBG local", clave, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var nombres = new SubjectAlternativeNameBuilder();
        nombres.AddDnsName("localhost");
        nombres.AddIpAddress(IPAddress.Loopback);
        if (ip != null) nombres.AddIpAddress(IPAddress.Parse(ip));
        pedido.CertificateExtensions.Add(nombres.Build());
        using var temporal = pedido.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        return new X509Certificate2(temporal.Export(X509ContentType.Pfx));     // así lo acepta el servidor web en Windows
    }
}

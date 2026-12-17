using System.Net.NetworkInformation;
using System.Net.Sockets;
using QRCoder;

namespace SCA.Presentacion.Utilidades;

/// <summary>Dibuja el QR como SVG. El QR lleva el enlace a la pantalla de asistencia con el token.</summary>
public static class GeneradorQR
{
    public static string Svg(string texto)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M);
        return new SvgQRCode(datos).GetGraphic(6, "#1d2125", "#ffffff");
    }

    /// <summary>QR como imagen PNG en base64 (para la credencial que se exporta en RF-03.02).</summary>
    public static string PngBase64(string texto)
    {
        using var generador = new QRCodeGenerator();
        using var datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.M);
        return Convert.ToBase64String(new PngByteQRCode(datos).GetGraphic(12));
    }

    /// <summary>
    /// Arma el enlace que abre el celular. Si la página se abrió con "localhost",
    /// se cambia por la IP de la computadora en la red, para que el celular pueda entrar.
    /// </summary>
    public static string EnlaceAsistencia(HttpRequest request, string token)
    {
        string host = request.Host.Host;
        if (host is "localhost" or "127.0.0.1") host = IpLocal() ?? host;
        string puerto = request.Host.Port is int p ? ":" + p : "";
        return $"{request.Scheme}://{host}{puerto}/Asistencia?token={Uri.EscapeDataString(token)}";
    }

    // Adaptadores que no son la red wifi/cable real (VPN, máquinas virtuales, WSL): el celular no llega por ellos.
    private static readonly string[] Virtuales = { "vpn", "virtual", "vmware", "vethernet", "hyper-v", "radmin", "tailscale", "zerotier", "hamachi" };

    /// <summary>IP de la computadora en la red: primero el wifi, luego un cable con puerta de enlace; nunca un adaptador virtual.</summary>
    private static string? IpLocal() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Where(n => !Virtuales.Any(v => (n.Name + " " + n.Description).Contains(v, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
            .ThenByDescending(n => n.GetIPProperties().GatewayAddresses.Any())
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)?.ToString();
}

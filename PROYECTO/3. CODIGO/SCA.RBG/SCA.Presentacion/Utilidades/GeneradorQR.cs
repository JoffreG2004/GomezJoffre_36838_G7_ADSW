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

    private static string? IpLocal() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Select(a => a.Address)
            .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork)?.ToString();
}

using System.Net.Http.Headers;

namespace Designs.Web.Services;

/// <summary>A printer the server can send print jobs to, from Designs:Printers in the settings.</summary>
public sealed class PrinterConfig
{
    public string Name { get; set; } = "";
    /// <summary>OctoPrint, Moonraker (Klipper: Mainsail/Fluidd) or PrusaLink.</summary>
    public string Type { get; set; } = "OctoPrint";
    /// <summary>The printer's address on the network, e.g. http://192.168.1.50.</summary>
    public string Url { get; set; } = "";
    public string ApiKey { get; set; } = "";
}

/// <summary>
/// Sends a sliced print job (G-code) to a networked printer: OctoPrint, Klipper's Moonraker, or Prusa's PrusaLink.
/// The server must be able to reach the printer's address, so this works when the tracker runs on the same network.
/// </summary>
public sealed class PrinterService(IHttpClientFactory http, IConfiguration config)
{
    public IReadOnlyList<PrinterConfig> Printers =>
        config.GetSection("Designs:Printers").Get<List<PrinterConfig>>()?.Where(p => p.Name.Length > 0 && p.Url.Length > 0).ToList() ?? [];

    public async Task<string?> SendAsync(PrinterConfig p, string fileName, Stream gcode, bool start, CancellationToken ct = default)
    {
        var name = Path.GetFileName(fileName);
        if (!name.EndsWith(".gcode", StringComparison.OrdinalIgnoreCase) && !name.EndsWith(".bgcode", StringComparison.OrdinalIgnoreCase)) name += ".gcode";
        var baseUrl = p.Url.TrimEnd('/');
        using var c = http.CreateClient("printer");
        c.Timeout = TimeSpan.FromMinutes(5);
        try
        {
            HttpResponseMessage res;
            switch (p.Type.Trim().ToLowerInvariant())
            {
                case "moonraker":
                case "klipper":
                {
                    using var form = new MultipartFormDataContent { { new StreamContent(gcode), "file", name } };
                    if (start) form.Add(new StringContent("true"), "print");
                    using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/server/files/upload") { Content = form };
                    if (p.ApiKey.Length > 0) req.Headers.Add("X-Api-Key", p.ApiKey);
                    res = await c.SendAsync(req, ct);
                    break;
                }
                case "prusalink":
                {
                    var body = new StreamContent(gcode);
                    body.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    using var req = new HttpRequestMessage(HttpMethod.Put, $"{baseUrl}/api/v1/files/usb/{Uri.EscapeDataString(name)}") { Content = body };
                    req.Headers.Add("X-Api-Key", p.ApiKey);
                    req.Headers.Add("Overwrite", "?1");
                    if (start) req.Headers.Add("Print-After-Upload", "?1");
                    res = await c.SendAsync(req, ct);
                    break;
                }
                default: // OctoPrint
                {
                    using var form = new MultipartFormDataContent { { new StreamContent(gcode), "file", name } };
                    form.Add(new StringContent(start ? "true" : "false"), "select");
                    form.Add(new StringContent(start ? "true" : "false"), "print");
                    using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/files/local") { Content = form };
                    req.Headers.Add("X-Api-Key", p.ApiKey);
                    res = await c.SendAsync(req, ct);
                    break;
                }
            }
            using (res)
                return res.IsSuccessStatusCode ? null : $"{p.Name} refused the job ({(int)res.StatusCode} {res.ReasonPhrase}). Check its address and API key.";
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return $"Couldn't reach {p.Name} at {p.Url}. Is it on, and on the same network as this server?";
        }
    }
}

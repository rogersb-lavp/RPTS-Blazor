using System.Security.Cryptography;
using System.Text.Json;
using Designs.Core;
using Designs.Infrastructure;

namespace Designs.Web.Services;

/// <summary>
/// Serves the parts library to KiCad as an HTTP library (KiCad 8 and newer): KiCad asks for categories, the parts
/// in a category, and each part's symbol, footprint and fields. KiCad sends the token in each request.
/// </summary>
public static class KicadLibraryApi
{
    public const string Root = "/kicad/v1/";

    /// <summary>The token KiCad must send: Designs:KicadToken, else one made once and kept in the data folder.</summary>
    public static string Token(IServiceProvider sp)
    {
        var cfg = sp.GetRequiredService<IConfiguration>()["Designs:KicadToken"];
        if (!string.IsNullOrWhiteSpace(cfg)) return cfg.Trim();
        var env = sp.GetRequiredService<IWebHostEnvironment>();
        var folder = sp.GetRequiredService<DesignsStorageOptions>().DataFolder;
        if (!Path.IsPathRooted(folder)) folder = Path.Combine(env.ContentRootPath, folder);
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, "kicad-token.txt");
        lock (typeof(KicadLibraryApi))
        {
            if (File.Exists(file) && File.ReadAllText(file).Trim() is { Length: >= 20 } t) return t;
            var made = Convert.ToHexString(RandomNumberGenerator.GetBytes(20)).ToLowerInvariant();
            File.WriteAllText(file, made);
            return made;
        }
    }

    public static void Map(WebApplication app)
    {
        // The library file for KiCad, for the owner only (it carries the token).
        app.MapGet("/kicad/library-file", (HttpContext http) =>
        {
            var root = $"{http.Request.Scheme}://{http.Request.Host}{http.Request.PathBase}{Root}";
            var text = KicadLib.HttpLibFile(root, Token(http.RequestServices));
            return Results.File(System.Text.Encoding.UTF8.GetBytes(text), "application/json", "DTS Parts.kicad_httplib");
        }).RequireAuthorization("Admin");

        var g = app.MapGroup("/kicad/v1").AllowAnonymous();

        bool Allowed(HttpContext http)
        {
            var sent = http.Request.Headers.Authorization.ToString();
            if (sent.StartsWith("Token ", StringComparison.OrdinalIgnoreCase)) sent = sent[6..];
            var want = Token(http.RequestServices);
            return sent.Length > 0 && CryptographicOperations.FixedTimeEquals(System.Text.Encoding.UTF8.GetBytes(sent.Trim()), System.Text.Encoding.UTF8.GetBytes(want));
        }

        g.MapGet("/", (HttpContext http) => Allowed(http) ? Results.Json(new { categories = "", parts = "" }) : Results.Unauthorized());

        g.MapGet("/categories.json", async (HttpContext http, IPartStore parts) =>
        {
            if (!Allowed(http)) return Results.Unauthorized();
            var cats = KicadLib.Categories(await parts.ListAsync());
            return Results.Json(cats.Select(c => new { id = c.Id.ToString(), name = c.Name, description = $"{c.Count} parts" }));
        });

        g.MapGet("/parts/category/{id}.json", async (string id, HttpContext http, IPartStore parts) =>
        {
            if (!Allowed(http)) return Results.Unauthorized();
            var all = await parts.ListAsync();
            var cat = KicadLib.Categories(all).FirstOrDefault(c => c.Id.ToString() == id);
            if (cat.Name is null) return Results.NotFound();
            var list = all.Where(KicadLib.Ready).Where(p => (p.Category.Length > 0 ? p.Category : "Uncategorized") == cat.Name).OrderBy(p => p.Number);
            return Results.Json(list.Select(p => new { id = p.Id.ToString(), name = Name(p), description = p.Description }));
        });

        g.MapGet("/parts/{id}.json", async (string id, HttpContext http, IPartStore parts) =>
        {
            if (!Allowed(http)) return Results.Unauthorized();
            if (!int.TryParse(id, out var pid) || await parts.GetAsync(pid) is not { } p || !KicadLib.Ready(p)) return Results.NotFound();
            var k = KicadLib.Effective(p);
            var src = p.Preferred;
            object F(string v, bool show = false) => new { value = v, visible = show ? "True" : "False" };
            var fields = new Dictionary<string, object>
            {
                ["value"] = F(k.Value.Length > 0 ? k.Value : p.Number, true),
                ["footprint"] = F(k.Footprint),
                ["datasheet"] = F(k.Datasheet),
                ["description"] = F(p.Description),
                ["DTS Part"] = F(p.Number),
                ["MPN"] = F(src?.Mpn ?? ""),
                ["Manufacturer"] = F(src?.Manufacturer ?? ""),
            };
            return Results.Json(new
            {
                id = p.Id.ToString(), name = Name(p), symbolIdStr = k.Symbol,
                exclude_from_bom = k.ExcludeFromBom ? "True" : "False", exclude_from_board = "False", exclude_from_sim = "True",
                fields,
            });
        });
    }

    private static string Name(Part p)
    {
        var d = p.Description.Length > 48 ? p.Description[..48] + "…" : p.Description;
        return $"{p.Number} {d}".Trim();
    }
}

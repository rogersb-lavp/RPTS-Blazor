using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace Designs.Web.Services;

public sealed record GhCommit(string Sha, string Message, string Author, DateTime When, string Url);
public sealed record GhRun(string Name, string Status, string Conclusion, string Sha, DateTime When, string Url);
public sealed record GhRelease(string Tag, string Name, DateTime When, string Url, bool Draft, bool Pre);
public sealed record GhRepo(
    string FullName, string Description, string Url, string DefaultBranch, bool Private, DateTime? Pushed,
    int OpenIssues, string Language, List<string> Branches, List<GhCommit> Commits, List<GhRelease> Releases, List<GhRun> Runs);

/// <summary>Result of a GitHub call: the value, or a plain-words reason it didn't work.</summary>
public sealed record GhResult<T>(T? Value, string? Problem);

/// <summary>
/// Reads a project's GitHub repo (latest commits, branches, releases) and can write the project's particulars
/// into it as DTS-PROJECT.md. Public repos are read without a token; private repos and writing need
/// Designs:GitHubToken (a fine-grained token with Contents read/write on the repo).
/// </summary>
public sealed class GitHubService(IHttpClientFactory http, IMemoryCache cache, IConfiguration config)
{
    public const string ProjectFile = "DTS-PROJECT.md";
    public bool CanWrite => Token.Length > 0;
    private string Token => config["Designs:GitHubToken"] ?? "";

    private HttpClient Client()
    {
        var c = http.CreateClient("github");
        c.BaseAddress = new Uri("https://api.github.com/");
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DesignTracker", "1.0"));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        c.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        if (Token.Length > 0) c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        c.Timeout = TimeSpan.FromSeconds(15);
        return c;
    }

    public async Task<GhResult<GhRepo>> GetAsync(string owner, string repo, string branch, bool fresh = false, CancellationToken ct = default)
    {
        var key = $"gh:{owner}/{repo}@{branch}";
        if (!fresh && cache.TryGetValue(key, out GhResult<GhRepo>? hit) && hit is not null) return hit;
        GhResult<GhRepo> r;
        try
        {
            using var c = Client();
            using var info = await c.GetAsync($"repos/{owner}/{repo}", ct);
            if (!info.IsSuccessStatusCode) return Fail(info.StatusCode);
            var j = JsonDocument.Parse(await info.Content.ReadAsStringAsync(ct)).RootElement;
            var def = Str(j, "default_branch");
            var b = string.IsNullOrWhiteSpace(branch) ? def : branch.Trim();

            var commits = new List<GhCommit>();
            using (var res = await c.GetAsync($"repos/{owner}/{repo}/commits?sha={Uri.EscapeDataString(b)}&per_page=10", ct))
                if (res.IsSuccessStatusCode)
                    foreach (var x in JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement.EnumerateArray())
                    {
                        var cm = x.GetProperty("commit");
                        commits.Add(new(Str(x, "sha")[..7], Str(cm, "message").Split('\n')[0], Str(cm.GetProperty("author"), "name"),
                            cm.GetProperty("author").TryGetProperty("date", out var dt) ? dt.GetDateTime().ToLocalTime() : default, Str(x, "html_url")));
                    }

            var branches = new List<string>();
            using (var res = await c.GetAsync($"repos/{owner}/{repo}/branches?per_page=50", ct))
                if (res.IsSuccessStatusCode)
                    branches = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement.EnumerateArray().Select(x => Str(x, "name")).ToList();

            var releases = new List<GhRelease>();
            using (var res = await c.GetAsync($"repos/{owner}/{repo}/releases?per_page=5", ct))
                if (res.IsSuccessStatusCode)
                    foreach (var x in JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement.EnumerateArray())
                        releases.Add(new(Str(x, "tag_name"), Str(x, "name"),
                            x.TryGetProperty("published_at", out var p) && p.ValueKind == JsonValueKind.String ? p.GetDateTime().ToLocalTime() : default,
                            Str(x, "html_url"), x.TryGetProperty("draft", out var d) && d.GetBoolean(), x.TryGetProperty("prerelease", out var pr) && pr.GetBoolean()));

            var runs = new List<GhRun>();
            using (var res = await c.GetAsync($"repos/{owner}/{repo}/actions/runs?branch={Uri.EscapeDataString(b)}&per_page=6", ct))
                if (res.IsSuccessStatusCode)
                    foreach (var x in JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement.GetProperty("workflow_runs").EnumerateArray())
                        runs.Add(new(Str(x, "name"), Str(x, "status"), Str(x, "conclusion"), Str(x, "head_sha") is { Length: >= 7 } sh ? sh[..7] : "",
                            x.TryGetProperty("created_at", out var ca) && ca.ValueKind == JsonValueKind.String ? ca.GetDateTime().ToLocalTime() : default, Str(x, "html_url")));

            r = new(new GhRepo(Str(j, "full_name"), Str(j, "description"), Str(j, "html_url"), def, j.TryGetProperty("private", out var pv) && pv.GetBoolean(),
                j.TryGetProperty("pushed_at", out var pa) && pa.ValueKind == JsonValueKind.String ? pa.GetDateTime().ToLocalTime() : null,
                j.TryGetProperty("open_issues_count", out var oi) ? oi.GetInt32() : 0, Str(j, "language"), branches, commits, releases, runs), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            r = new(null, $"Couldn't reach GitHub ({ex.GetType().Name.Replace("Exception", "")}).");
        }
        cache.Set(key, r, TimeSpan.FromMinutes(r.Value is null ? 0.5 : 2));
        return r;
    }

    /// <summary>The repos the server's token can see, newest push first, for a pick list (empty without a token).</summary>
    public async Task<List<string>> MyReposAsync(CancellationToken ct = default)
    {
        if (!CanWrite) return [];
        if (cache.TryGetValue("gh:myrepos", out List<string>? hit) && hit is not null) return hit;
        var list = new List<string>();
        try
        {
            using var c = Client();
            using var res = await c.GetAsync("user/repos?per_page=100&sort=pushed", ct);
            if (res.IsSuccessStatusCode)
                list = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct)).RootElement.EnumerateArray().Select(x => Str(x, "full_name")).Where(n => n.Length > 0).ToList();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException) { }
        cache.Set("gh:myrepos", list, TimeSpan.FromMinutes(list.Count == 0 ? 0.5 : 5));
        return list;
    }

    /// <summary>Creates or updates DTS-PROJECT.md on the branch, as one commit.</summary>
    public async Task<GhResult<string>> WriteProjectFileAsync(string owner, string repo, string branch, string markdown, string who, CancellationToken ct = default)
    {
        if (!CanWrite) return new(null, "Writing to GitHub needs a token. Set Designs:GitHubToken on the server.");
        try
        {
            using var c = Client();
            var path = $"repos/{owner}/{repo}/contents/{ProjectFile}";
            string? sha = null;
            using (var get = await c.GetAsync($"{path}?ref={Uri.EscapeDataString(branch)}", ct))
                if (get.IsSuccessStatusCode)
                    sha = Str(JsonDocument.Parse(await get.Content.ReadAsStringAsync(ct)).RootElement, "sha");
            var body = new Dictionary<string, object?>
            {
                ["message"] = $"Update {ProjectFile} from the Design Tracker{(who.Length > 0 ? $" ({who})" : "")}",
                ["content"] = Convert.ToBase64String(Encoding.UTF8.GetBytes(markdown)),
                ["branch"] = branch,
            };
            if (sha is not null) body["sha"] = sha;
            using var put = await c.PutAsync(path, new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"), ct);
            if (!put.IsSuccessStatusCode) return new(null, Fail(put.StatusCode).Problem);
            var j = JsonDocument.Parse(await put.Content.ReadAsStringAsync(ct)).RootElement;
            cache.Remove($"gh:{owner}/{repo}@{branch}");
            return new(Str(j.GetProperty("commit"), "html_url"), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new(null, $"Couldn't reach GitHub ({ex.GetType().Name.Replace("Exception", "")}).");
        }
    }

    private static GhResult<GhRepo> Fail(HttpStatusCode code) => new(null, code switch
    {
        HttpStatusCode.NotFound => "GitHub can't find that repo. Check the owner and name; if it's private, the token must be given access to this repo.",
        HttpStatusCode.Unauthorized => "GitHub refused the server's token. It may have expired.",
        HttpStatusCode.Forbidden => "GitHub refused (rate limit, or the token can't use this repo).",
        HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity => "GitHub refused the change (the branch may be protected or missing).",
        _ => $"GitHub answered {(int)code}.",
    });

    private static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
}

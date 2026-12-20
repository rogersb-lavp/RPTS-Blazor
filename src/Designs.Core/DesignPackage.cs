using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Designs.Core;

/// <summary>
/// A whole design in one .zip: <c>design.json</c> (this object) plus the files it lists under <c>files/</c>.
/// Ids inside the package are local to it; the importer gives everything new ids and keeps the links.
/// </summary>
public sealed class DesignPackage
{
    public const string FormatName = "dts-design";
    public string Format { get; set; } = FormatName;
    public int Version { get; set; } = 1;
    public DateTime Created { get; set; } = DateTime.Now;
    public string CreatedBy { get; set; } = "";
    /// <summary>Where the content came from, in a sentence.</summary>
    public string Source { get; set; } = "";
    public Design Design { get; set; } = new();
    /// <summary>Library parts the BOM uses; BOM lines point at these by their package id.</summary>
    public List<Part> Parts { get; set; } = [];
    public List<PackageFile> Files { get; set; } = [];
    /// <summary>Things the person should check after importing.</summary>
    public List<string> CheckList { get; set; } = [];

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };
}

/// <summary>A file for the vault. <see cref="Id"/> is what requirement links use inside the package.</summary>
public sealed class PackageFile
{
    public int Id { get; set; }
    public string Revision { get; set; } = "A";
    public FileKind Kind { get; set; } = FileKind.Other;
    public string Name { get; set; } = "";
    public string Note { get; set; } = "";
    /// <summary>Path of the bytes inside the zip, e.g. "files/P139Listener-e1dd1e8.zip".</summary>
    public string Path { get; set; } = "";
    public string FileName { get; set; } = "";
    public string Comment { get; set; } = "";
    public DateTime Uploaded { get; set; } = DateTime.Now;
    public string UploadedBy { get; set; } = "";
}

/// <summary>What an import would do, shown before anything is saved.</summary>
public sealed class ImportPreview
{
    public required DesignPackage Package { get; init; }
    public required byte[] Zip { get; init; }
    /// <summary>For each package part: the library part it matches (same number or same MPN), or null to add it.</summary>
    public List<(Part Incoming, Part? Existing)> PartMatches { get; } = [];
    public string Number { get; set; } = "";
    public bool NumberTaken { get; set; }
    public List<string> Problems { get; } = [];
    public long FileBytes { get; set; }
}

public sealed class DesignImporter(IDesignStore designs, IPartStore parts, IFileStore files, IBlobStore blobs)
{
    public const long MaxPackageBytes = 200L * 1024 * 1024;

    /// <summary>Reads a package and works out what importing it would do. Saves nothing.</summary>
    public async Task<ImportPreview> PreviewAsync(Stream zipStream, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await zipStream.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();

        DesignPackage pkg;
        using (var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read))
        {
            var entry = zip.GetEntry("design.json") ?? throw new InvalidDataException("This zip has no design.json, so it isn't a design package.");
            await using var js = entry.Open();
            pkg = await JsonSerializer.DeserializeAsync<DesignPackage>(js, DesignPackage.Json, ct)
                  ?? throw new InvalidDataException("design.json is empty.");
            if (pkg.Format != DesignPackage.FormatName) throw new InvalidDataException($"design.json says it is \"{pkg.Format}\", not a design package.");
            if (pkg.Version > 1) throw new InvalidDataException($"This package is version {pkg.Version}; this copy of DTS reads version 1.");

            var preview = new ImportPreview { Package = pkg, Zip = bytes };
            foreach (var f in pkg.Files)
            {
                var e = zip.GetEntry(f.Path);
                if (e is null) preview.Problems.Add($"The file \"{f.Name}\" is listed but missing from the zip; it will be skipped.");
                else preview.FileBytes += e.Length;
            }

            var library = await parts.ListAsync(ct);
            foreach (var p in pkg.Parts)
            {
                var mpns = p.Sources.Select(s => s.Mpn.Trim()).Where(m => m.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var hit = library.FirstOrDefault(l => mpns.Count > 0 && l.Sources.Any(s => mpns.Contains(s.Mpn.Trim())))
                          ?? library.FirstOrDefault(l => l.Number.Length > 0 && l.Number.Equals(p.Number, StringComparison.OrdinalIgnoreCase)
                                                         && l.Description.Equals(p.Description, StringComparison.OrdinalIgnoreCase));
                preview.PartMatches.Add((p, hit));
            }

            var taken = (await designs.ListAsync(ct)).Select(d => d.Number).ToHashSet(StringComparer.OrdinalIgnoreCase);
            preview.Number = pkg.Design.Number.Trim();
            preview.NumberTaken = preview.Number.Length > 0 && taken.Contains(preview.Number);
            return preview;
        }
    }

    /// <summary>Creates the design, adds the parts it needs, and puts its files in the vault. Returns the new design's id.</summary>
    public async Task<int> ImportAsync(ImportPreview preview, string who, CancellationToken ct = default)
    {
        var pkg = preview.Package;
        var d = pkg.Design;

        // Parts first, so BOM lines can point at real library ids.
        var partIds = new Dictionary<int, int>();
        var library = await parts.ListAsync(ct);
        foreach (var (incoming, existing) in preview.PartMatches)
        {
            if (existing is not null) { partIds[incoming.Id] = existing.Id; continue; }
            var localId = incoming.Id;
            incoming.Id = 0;
            if (library.Any(l => l.Number.Equals(incoming.Number, StringComparison.OrdinalIgnoreCase))) incoming.Number = "";
            foreach (var s in incoming.Sources) s.SupplierId = null;
            incoming.Updated = DateTime.Now;
            partIds[localId] = await parts.AddAsync(incoming, ct);
        }
        foreach (var line in d.Bom)
        {
            line.SupplierId = null;
            if (line.PartId is { } pid) line.PartId = partIds.TryGetValue(pid, out var real) ? real : null;
        }
        foreach (var c in d.Conversations) c.SupplierId = null;

        // The design itself. A number already in use is left blank so the store gives the next free one.
        d.Id = 0;
        if (preview.NumberTaken) d.Number = "";
        d.LastChanged = DateTime.Now;
        Reqs.Ensure(d);
        var designId = await designs.AddAsync(d, ct);

        // Files into the vault, as version 1 of each.
        var fileIds = new Dictionary<int, int>();
        using (var zip = new ZipArchive(new MemoryStream(preview.Zip), ZipArchiveMode.Read))
        {
            foreach (var f in pkg.Files)
            {
                var entry = zip.GetEntry(f.Path);
                if (entry is null) continue;
                await using var s = entry.Open();
                var (key, size) = await blobs.SaveAsync(s, ct);
                var df = new DesignFile
                {
                    DesignId = designId, Revision = f.Revision, Kind = f.Kind, Name = f.Name, Note = f.Note, Added = DateTime.Now,
                    Versions =
                    [
                        new FileVersion
                        {
                            Number = 1, BlobKey = key, Size = size,
                            FileName = f.FileName.Length > 0 ? f.FileName : System.IO.Path.GetFileName(f.Path),
                            ContentType = ContentTypeOf(f.FileName.Length > 0 ? f.FileName : f.Path),
                            Uploaded = f.Uploaded, UploadedBy = f.UploadedBy.Length > 0 ? f.UploadedBy : who,
                            Comment = f.Comment.Length > 0 ? f.Comment : "Imported",
                        },
                    ],
                };
                fileIds[f.Id] = await files.AddAsync(df, ct);
            }
        }

        // Point requirement links at the new file and part ids.
        var saved = await designs.GetAsync(designId, ct);
        if (saved is not null)
        {
            var changed = false;
            foreach (var r in saved.Requirements)
            foreach (var link in r.DesignRefs)
            {
                if (link.TargetId is not { } t) continue;
                if (link.Kind == RefKind.File) { link.TargetId = fileIds.TryGetValue(t, out var nf) ? nf : null; changed = true; }
                else if (link.Kind == RefKind.Part) { link.TargetId = partIds.TryGetValue(t, out var np) ? np : null; changed = true; }
            }
            if (changed) await designs.UpdateAsync(saved, ct);
        }
        return designId;
    }

    private static string ContentTypeOf(string name) => System.IO.Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".zip" => "application/zip",
        ".pdf" => "application/pdf",
        ".md" => "text/markdown",
        ".txt" or ".log" => "text/plain",
        ".csv" => "text/csv",
        ".json" => "application/json",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };
}

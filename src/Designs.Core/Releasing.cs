namespace Designs.Core;

/// <summary>The rules for releasing a revision.</summary>
public static class Releasing
{
    /// <summary>
    /// Whether the revision now in work may be released, and if not, why. The first release of a design needs no
    /// change request; after that, a change request for this revision must be Approved.
    /// </summary>
    public static (bool Ok, string Why, ChangeRequest? Change) CanRelease(Design d, IReadOnlyList<Release> releases)
    {
        if (releases.Any(r => r.Revision.Equals(d.Revision, StringComparison.OrdinalIgnoreCase)))
            return (false, $"Rev {d.Revision} is already released.", null);
        var cr = d.Changes.FirstOrDefault(c => c.ToRev.Equals(d.Revision, StringComparison.OrdinalIgnoreCase) && c.Status == ChangeStatus.Approved);
        if (releases.Count == 0) return (true, "First release: no change request needed.", cr);
        if (cr is null)
            return (false, $"Releasing Rev {d.Revision} needs an Approved change request to Rev {d.Revision} (Changes tab).", null);
        return (true, $"{cr.Number} is approved.", cr);
    }

    /// <summary>Freezes the design as it stands into a release of its current revision.</summary>
    public static Release Make(Design d, IReadOnlyDictionary<int, Part> parts, IReadOnlyDictionary<int, Supplier> suppliers,
        IEnumerable<DesignFile> files, string by, ChangeRequest? change, string note, DateTime? when = null) => new()
    {
        DesignId = d.Id,
        Revision = d.Revision,
        Released = when ?? DateTime.Now,
        ReleasedBy = by,
        ChangeNumber = change?.Number ?? "",
        Note = note,
        Snapshot = new ReleaseSnapshot
        {
            Name = d.Name,
            Stage = d.Stage,
            Bom = Bom.Snapshot(d, parts, suppliers),
            // Frozen with the status V&V showed at release time, so "Verified" in a release means verified then.
            Requirements = d.Requirements.Select(r =>
            {
                var copy = System.Text.Json.JsonSerializer.Deserialize<Requirement>(System.Text.Json.JsonSerializer.Serialize(r))!;
                var st = Reqs.Status(d, r);
                copy.Verified = st.Verified;
                copy.VerifiedBy = st.Label;
                return copy;
            }).ToList(),
            Files = files.Where(f => f.Revision.Equals(d.Revision, StringComparison.OrdinalIgnoreCase) && f.Latest is not null)
                .Select(f => new SnapFile(f.Id, f.Kind, f.Name, f.Latest!.Number, f.Latest.FileName, f.Latest.Size)).ToList(),
        },
    };

    /// <summary>After a release: mark its change request Released and move the design to the next revision letter.</summary>
    public static void Advance(Design d, ChangeRequest? change, string by = "")
    {
        if (change is not null)
        {
            change.Status = ChangeStatus.Released;
            ChangeFlow.Log(change, by, "Released", $"Rev {d.Revision} released");
        }
        d.Revision = Bom.NextRevision(d.Revision);
    }
}

namespace Designs.Core;

/// <summary>A circuit together with the software that runs on it and the mechanical parts made for it.</summary>
public sealed record SystemGroup(Design Circuit, List<Design> Software, List<Design> Mechanical);

/// <summary>
/// Groups designs into systems from links they already carry: a software project's "Runs with hardware"
/// and a mechanical part's "Goes with". Nothing extra is stored.
/// </summary>
public static class SystemView
{
    public static (List<SystemGroup> Systems, List<Design> Loose) Build(IEnumerable<Design> designs)
    {
        var all = designs.OrderBy(d => d.Number).ToList();
        var byId = all.ToDictionary(d => d.Id);
        var home = all.Where(d => d.Kind != ProjectKind.Hardware).ToDictionary(d => d.Id, d => CircuitOf(d, byId));
        var systems = all.Where(d => d.Kind == ProjectKind.Hardware && home.ContainsValue(d.Id))
            .Select(c => new SystemGroup(c,
                all.Where(d => d.Kind == ProjectKind.Software && home[d.Id] == c.Id).ToList(),
                all.Where(d => d.Kind == ProjectKind.Part3D && home[d.Id] == c.Id).ToList()))
            .ToList();
        var used = systems.Select(s => s.Circuit.Id).ToHashSet();
        var loose = all.Where(d => d.Kind == ProjectKind.Hardware ? !used.Contains(d.Id) : home[d.Id] is null).ToList();
        return (systems, loose);
    }

    /// <summary>The circuit a design belongs to. A part made for a software project follows that project to its circuit.</summary>
    private static int? CircuitOf(Design d, Dictionary<int, Design> byId)
    {
        var link = d.Kind == ProjectKind.Software ? d.Software.HardwareDesignId : d.Print.ForDesignId;
        if (link is not { } id || !byId.TryGetValue(id, out var t)) return null;
        if (t.Kind == ProjectKind.Hardware) return t.Id;
        // one hop only, so a bad link can never loop
        return t.Kind == ProjectKind.Software && t.Software.HardwareDesignId is { } hw && byId.TryGetValue(hw, out var c) && c.Kind == ProjectKind.Hardware ? hw : null;
    }
}

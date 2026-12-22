using Designs.Core;

namespace Designs.Tests;

public class SystemViewTests
{
    private static Design D(int id, ProjectKind k, int? link = null) => new()
    {
        Id = id, Number = $"X-{id:000}", Kind = k,
        Software = new() { HardwareDesignId = k == ProjectKind.Software ? link : null },
        Print = new() { ForDesignId = k == ProjectKind.Part3D ? link : null },
    };

    [Fact]
    public void Groups_by_link_and_lists_the_rest()
    {
        var (systems, loose) = SystemView.Build([
            D(1, ProjectKind.Hardware), D(2, ProjectKind.Hardware),
            D(3, ProjectKind.Software, 1), D(4, ProjectKind.Part3D, 3), D(5, ProjectKind.Part3D, 1),
            D(6, ProjectKind.Software), D(7, ProjectKind.Part3D, 99)]);
        var s = Assert.Single(systems);
        Assert.Equal(1, s.Circuit.Id);
        Assert.Equal([3], s.Software.Select(x => x.Id));
        Assert.Equal([4, 5], s.Mechanical.Select(x => x.Id));
        Assert.Equal([2, 6, 7], loose.Select(x => x.Id));   // unlinked, or linked to something deleted
    }
}

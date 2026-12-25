namespace Tracker.Kit;

/// <summary>
/// What makes one tracker different from another in the shared shell:
/// its name, its menu, its search, its contact address and its demo banner.
/// Set once in Program.cs with <c>builder.Services.AddTrackerKit(o => { ... })</c>.
/// </summary>
public sealed class KitOptions
{
    /// <summary>Large name at the top of the sidebar, e.g. "RPTS".</summary>
    public string AppName { get; set; } = "Tracker";

    /// <summary>Small lines under the name; each item is one line.</summary>
    public List<string> Subtitle { get; set; } = [];

    /// <summary>Sidebar links, in order. A <see cref="NavItem.Group"/> starts a small heading above that item.</summary>
    public List<NavItem> Nav { get; set; } = [];

    /// <summary>Words in the top-bar search button, e.g. "Find a project".</summary>
    public string SearchLabel { get; set; } = "Search";

    /// <summary>Placeholder inside the search box.</summary>
    public string SearchPlaceholder { get; set; } = "Type to search";

    /// <summary>Only people in this role get the search box; null means everyone.</summary>
    public string? SearchRole { get; set; }

    /// <summary>Address for the "Contact us" link; leave empty to hide it.</summary>
    public string? ContactEmail { get; set; }

    /// <summary>Subject line for the contact email.</summary>
    public string ContactSubject { get; set; } = "Question";

    /// <summary>Claim that holds the person's display name in the sidebar footer; falls back to the sign-in name.</summary>
    public string DisplayNameClaim { get; set; } = "kit:display-name";

    /// <summary>Put Day and Night buttons beside the name in the sidebar, in place of the switch in the top bar.</summary>
    public bool ThemeInSidebar { get; set; }

    /// <summary>Text of the yellow banner across the top; null hides it (use it for demo data).</summary>
    public string? DemoBanner { get; set; }
}

/// <summary>One sidebar link.</summary>
/// <param name="Href">Where it goes, e.g. "/projects".</param>
/// <param name="Icon">A name known to the kit's &lt;Icon&gt; component, e.g. "projects".</param>
/// <param name="Label">The words on the button.</param>
/// <param name="ExactMatch">Highlight only on this exact address (use for "/").</param>
/// <param name="Role">Show only to users in this role, e.g. "Admin".</param>
/// <param name="Group">A small heading shown above this item, e.g. "Help".</param>
public sealed record NavItem(string Href, string Icon, string Label, bool ExactMatch = false, string? Role = null, string? Group = null);

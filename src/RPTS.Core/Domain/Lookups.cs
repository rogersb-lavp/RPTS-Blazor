namespace RPTS.Core.Domain;

/// <summary>Pick lists carried over from the MVC edit view.</summary>
public static class Lookups
{
    public static readonly string[] ProjectTypes = ["ADM", "FRT", "KHIT", "KHT", "LTAP", "OHS", "PL", "RSF", "RSS", "SPR", "Other"];
    public static readonly string[] Entities = ["KTC", "Other"];
    public static readonly string[] Statuses = ["Active", "Pending", "Completed"];
    public static readonly string[] YesNo = ["Yes", "No"];
    public static readonly string[] TaskStatuses = ["Not Started", "In Progress", "Completed", "On Hold"];
    public static readonly string[] ProgramCategories =
    [
        "Bridge Preservation", "Construction Mgmt", "CV Technology-Policy", "Emerging Vehicle Technologies", "ITS",
        "Marketing and Outreach", "Occupational Safety-Health", "Other", "Planning", "Pavements and Materials",
        "Policy-Finance", "Project Development", "Research Program Mgmt", "Special Projects & Initiatives",
        "Structures", "Technology Transfer", "Traffic-Safety",
    ];

    /// <summary>Returns the list with <paramref name="current"/> added if a record holds a value that is not in it.</summary>
    public static IEnumerable<string> WithCurrent(IEnumerable<string> list, string? current)
    {
        var items = list.ToList();
        if (!string.IsNullOrWhiteSpace(current) && !items.Contains(current, StringComparer.OrdinalIgnoreCase))
            items.Insert(0, current);
        return items;
    }
}

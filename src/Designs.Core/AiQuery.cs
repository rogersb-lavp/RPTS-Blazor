using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Designs.Core;

/// <summary>What the person wants help with; it sets the instructions and the answer the AI is asked for.</summary>
public enum AiTopic { Question, SuggestRequirements, ReviewRequirements, ReviewBom, TestPlan, Schedule }

public sealed class AiQueryOptions
{
    public AiTopic Topic { get; set; } = AiTopic.Question;
    public string Question { get; set; } = "";
    public bool Summary { get; set; } = true;
    public bool Requirements { get; set; } = true;
    public bool Parameters { get; set; } = true;
    public bool Bom { get; set; } = true;
    public bool Tasks { get; set; }
    public bool Notes { get; set; }
    public bool Changes { get; set; }
}

/// <summary>What an AI sends back, in the format the query file asks for. Every list may be empty.</summary>
public sealed class AiAnswer
{
    [JsonPropertyName("dts_answer")] public int Version { get; set; } = 1;
    [JsonPropertyName("design")] public string Design { get; set; } = "";
    [JsonPropertyName("summary")] public string Summary { get; set; } = "";
    [JsonPropertyName("requirements")] public List<AiRequirement> Requirements { get; set; } = [];
    [JsonPropertyName("requirement_changes")] public List<AiRequirementChange> RequirementChanges { get; set; } = [];
    [JsonPropertyName("bom_changes")] public List<AiBomChange> BomChanges { get; set; } = [];
    [JsonPropertyName("tasks")] public List<AiTask> Tasks { get; set; } = [];
    [JsonPropertyName("notes")] public List<AiNote> Notes { get; set; } = [];
}

public sealed class AiRequirement
{
    [JsonPropertyName("text")] public string Text { get; set; } = "";
    [JsonPropertyName("target")] public string Target { get; set; } = "";
    [JsonPropertyName("rationale")] public string Rationale { get; set; } = "";
    [JsonPropertyName("priority")] public string Priority { get; set; } = "Should";
    [JsonPropertyName("category")] public string Category { get; set; } = "";
    [JsonPropertyName("parent")] public string Parent { get; set; } = "";
}

public sealed class AiRequirementChange
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("text")] public string? Text { get; set; }
    [JsonPropertyName("target")] public string? Target { get; set; }
    [JsonPropertyName("why")] public string Why { get; set; } = "";
}

public sealed class AiBomChange
{
    /// <summary>add, update or remove.</summary>
    [JsonPropertyName("action")] public string Action { get; set; } = "";
    [JsonPropertyName("refdes")] public string RefDes { get; set; } = "";
    [JsonPropertyName("mpn")] public string Mpn { get; set; } = "";
    [JsonPropertyName("manufacturer")] public string Manufacturer { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("qty")] public int? Qty { get; set; }
    [JsonPropertyName("why")] public string Why { get; set; } = "";
}

public sealed class AiTask
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("days")] public int? Days { get; set; }
    [JsonPropertyName("owner")] public string Owner { get; set; } = "";
}

public sealed class AiNote
{
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("body")] public string Body { get; set; } = "";
}

/// <summary>One thing the answer would change, shown for a yes or no before anything is applied.</summary>
public sealed class AiStep
{
    public string Kind { get; init; } = "";
    public string Title { get; init; } = "";
    public string Detail { get; init; } = "";
    public bool Take { get; set; } = true;
    public string? Problem { get; init; }
    internal Action<Design>? Apply { get; init; }
}

/// <summary>
/// A round trip to any AI without wiring one into the app: the query file carries the question, just the
/// parts of the design it needs, and a strict answer format; the answer comes back as text and is read
/// into steps the person accepts one by one.
/// </summary>
public static partial class AiQuery
{
    public const string Fence = "dts-answer";

    public static string TopicLabel(AiTopic t) => t switch
    {
        AiTopic.SuggestRequirements => "Suggest missing requirements",
        AiTopic.ReviewRequirements => "Review the requirements",
        AiTopic.ReviewBom => "Review the BOM (risks, alternates, cost)",
        AiTopic.TestPlan => "Plan how to test it",
        AiTopic.Schedule => "Break the work into tasks",
        _ => "Ask a question",
    };

    private static string TopicAsk(AiTopic t) => t switch
    {
        AiTopic.SuggestRequirements => "Suggest requirements this design is missing. Each one a single testable \"shall\" statement with a measurable target. Don't repeat ones it already has.",
        AiTopic.ReviewRequirements => "Review the requirements: find ones that are vague, untestable, duplicated or in conflict, and propose clearer wording and targets.",
        AiTopic.ReviewBom => "Review the BOM: parts at end of life or hard to buy, single-source risks, missing parts (decoupling, protection), cheaper or better alternates.",
        AiTopic.TestPlan => "Propose how to verify each requirement (test, analysis, inspection or review), as tasks with rough durations.",
        AiTopic.Schedule => "Break the remaining work into tasks with rough durations in days, in a sensible order.",
        _ => "Answer the question below.",
    };

    /// <summary>The query file, as Markdown, ready to upload to any AI.</summary>
    public static string Build(Design d, AiQueryOptions o, IReadOnlyDictionary<int, Part>? parts = null)
    {
        var sb = new StringBuilder();
        var kind = d.Kind switch { ProjectKind.Software => "software project", ProjectKind.Part3D => "3D-printed part", _ => "hardware design" };
        sb.AppendLine($"# Help request: {d.Number} {d.Name}");
        sb.AppendLine();
        sb.AppendLine($"I'm working on a {kind} in my design tracker. {TopicAsk(o.Topic)}");
        if (o.Question.Trim().Length > 0) { sb.AppendLine(); sb.AppendLine("## My question"); sb.AppendLine(); sb.AppendLine(o.Question.Trim()); }
        sb.AppendLine();
        sb.AppendLine("## How to answer");
        sb.AppendLine();
        sb.AppendLine("Explain your thinking in plain words first. Then, at the very end, give anything I should add or change");
        sb.AppendLine($"in ONE fenced code block whose language is `{Fence}`, exactly in this JSON shape, so my tracker can read it back.");
        sb.AppendLine("Leave out lists you have nothing for. Use the requirement IDs and reference designators shown below. Don't invent part numbers you aren't sure exist; describe the part instead.");
        sb.AppendLine();
        sb.AppendLine($"```{Fence}");
        sb.AppendLine($$"""
{
  "dts_answer": 1,
  "design": "{{d.Number}}",
  "summary": "one or two sentences",
  "requirements": [ { "text": "The device shall ...", "target": "e.g. 9-16 V", "rationale": "why", "priority": "Must|Should|Could", "category": "", "parent": "existing ID or empty" } ],
  "requirement_changes": [ { "id": "existing ID", "text": "new wording or null", "target": "new target or null", "why": "reason" } ],
  "bom_changes": [ { "action": "add|update|remove", "refdes": "C12", "mpn": "", "manufacturer": "", "description": "", "qty": 1, "why": "reason" } ],
  "tasks": [ { "name": "what to do", "days": 2, "owner": "" } ],
  "notes": [ { "title": "", "body": "anything worth keeping" } ]
}
""");
        sb.AppendLine("```");
        sb.AppendLine();
        sb.AppendLine("## The design");
        sb.AppendLine();
        if (o.Summary)
        {
            sb.AppendLine($"- Number: {d.Number}, revision {d.Revision}, stage {d.Stage.Label(d.Kind)}");
            if (d.Summary.Trim().Length > 0) sb.AppendLine($"- Summary: {Flat(d.Summary)}");
            if (d.Kind == ProjectKind.Software)
            {
                var s = d.Software;
                sb.AppendLine($"- Does: {Flat(s.Purpose)}");
                sb.AppendLine($"- Needs: {Flat(s.Needs)}");
                sb.AppendLine($"- Built with: {s.Toolchain} / {s.Language} {s.Framework}; builds into {s.Output}; runs on {s.RunsOn}");
            }
            if (d.Kind == ProjectKind.Part3D)
            {
                var p = d.Print;
                sb.AppendLine($"- Purpose: {Flat(p.Purpose)}");
                sb.AppendLine($"- Modeled in {p.CadTool}; printed in {p.Material} on {p.Printer} with {p.Slicer}; {p.LayerHeight} layers, {p.Infill} infill, supports: {p.Supports}");
            }
        }
        if (o.Requirements && d.Requirements.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### Requirements");
            sb.AppendLine();
            sb.AppendLine("| ID | Requirement | Target | Priority |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var r in d.Requirements.OrderBy(r => r.Identifier, StringComparer.OrdinalIgnoreCase))
                sb.AppendLine($"| {r.Identifier} | {Cell(r.Text)} | {Cell(r.Target)} | {r.Priority} |");
        }
        if (o.Parameters && d.Parameters.Count > 0)
        {
            var v = Parameters.Evaluate(d, parts);
            sb.AppendLine();
            sb.AppendLine("### Parameters");
            sb.AppendLine();
            foreach (var p in d.Parameters)
                sb.AppendLine($"- {p.Name} = {(v.TryGetValue(p.Name.Trim(), out var pv) ? Parameters.Format(pv.Value, p.Unit) : "?")}{(p.Expr.TrimStart().StartsWith('=') ? $" (formula {p.Expr.Trim()})" : "")}");
        }
        if (o.Bom && d.Bom.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### BOM");
            sb.AppendLine();
            sb.AppendLine("| Ref | Qty | Description | MPN | Manufacturer | Lifecycle |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (var r in Bom.Rows(d, parts ?? new Dictionary<int, Part>()))
                sb.AppendLine($"| {Cell(r.Line.RefDes)} | {r.Line.Qty} | {Cell(r.Description)} | {Cell(r.Mpn)} | {Cell(r.Manufacturer)} | {r.Lifecycle.Label()} |");
        }
        if (o.Tasks && d.Tasks.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### Tasks");
            sb.AppendLine();
            foreach (var t in d.Tasks) sb.AppendLine($"- {t.Name} ({t.Pct}% done{(t.Due is { } due ? $", due {due:yyyy-MM-dd}" : "")})");
        }
        if (o.Notes && d.Notes.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### Research notes");
            foreach (var n in d.Notes.OrderByDescending(n => n.Date).Take(15)) { sb.AppendLine(); sb.AppendLine($"**{n.Title}** ({n.Date:yyyy-MM-dd}): {Flat(n.Body)}"); }
        }
        if (o.Changes && d.Changes.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("### Change requests");
            sb.AppendLine();
            foreach (var c in d.Changes) sb.AppendLine($"- {c.Number} ({c.Status}): {Flat(c.Reason)}");
        }
        sb.AppendLine();
        sb.AppendLine($"_Made by the Design Tracker on {DateTime.Now:yyyy-MM-dd HH:mm}._");
        return sb.ToString();
    }

    [GeneratedRegex(@"```\s*dts-answer\s*\r?\n(?<j>[\s\S]*?)```", RegexOptions.IgnoreCase)] private static partial Regex Fenced();
    [GeneratedRegex(@"```(?:json)?\s*\r?\n(?<j>\{[\s\S]*?""dts_answer""[\s\S]*?\})\s*```", RegexOptions.IgnoreCase)] private static partial Regex JsonFence();

    /// <summary>Reads the answer block out of whatever the AI sent back (the whole reply pasted, or just the JSON).</summary>
    public static (AiAnswer? Answer, string? Problem) Parse(string reply)
    {
        var text = (reply ?? "").Trim();
        if (text.Length == 0) return (null, "Paste the AI's answer, or upload it as a file.");
        string? json = null;
        var m = Fenced().Match(text);
        if (m.Success) json = m.Groups["j"].Value;
        else if (JsonFence().Match(text) is { Success: true } j) json = j.Groups["j"].Value;
        else if (text.StartsWith('{')) json = text;
        else
        {
            var at = text.IndexOf("\"dts_answer\"", StringComparison.Ordinal);
            if (at >= 0)
            {
                var start = text.LastIndexOf('{', at);
                var end = text.LastIndexOf('}');
                if (start >= 0 && end > start) json = text[start..(end + 1)];
            }
        }
        if (json is null) return (null, $"There's no `{Fence}` block in the answer. Ask the AI to finish with the block the query file describes.");
        try
        {
            var a = JsonSerializer.Deserialize<AiAnswer>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip });
            return a is null ? (null, "The answer block is empty.") : (a, null);
        }
        catch (JsonException ex)
        {
            return (null, $"The answer block isn't valid JSON ({ex.Message.Split('.')[0]}). Ask the AI to fix the {Fence} block.");
        }
    }

    /// <summary>Turns an answer into steps against this design. Nothing changes until <see cref="Apply"/>.</summary>
    public static List<AiStep> Plan(Design d, AiAnswer a, string by)
    {
        var steps = new List<AiStep>();
        var byId = d.Requirements.Where(r => r.Identifier.Length > 0).GroupBy(r => r.Identifier.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var r in a.Requirements.Where(r => r.Text.Trim().Length > 0))
        {
            var parent = r.Parent.Trim().Length > 0 && byId.TryGetValue(r.Parent.Trim(), out var p) ? p : null;
            steps.Add(new AiStep
            {
                Kind = "New requirement", Title = r.Text.Trim(),
                Detail = string.Join(" · ", new[] { r.Target.Length > 0 ? $"Target {r.Target}" : "", r.Priority, parent is null ? "" : $"under {parent.Identifier}", r.Rationale }.Where(x => x.Length > 0)),
                Apply = des =>
                {
                    Reqs.Ensure(des);
                    var doc = AiDoc(des);
                    des.Requirements.Add(new Requirement
                    {
                        Identifier = Reqs.NextIdentifier(des, doc.Id), DocId = doc.Id, Text = r.Text.Trim(), Target = r.Target.Trim(), Rationale = r.Rationale.Trim(),
                        Priority = r.Priority is "Must" or "Should" or "Could" ? r.Priority : "Should", Category = r.Category.Trim(),
                        ParentIds = parent is null ? [] : [parent.Id],
                    });
                },
            });
        }

        foreach (var c in a.RequirementChanges)
        {
            if (!byId.TryGetValue(c.Id.Trim(), out var r))
            {
                steps.Add(new AiStep { Kind = "Change requirement", Title = c.Id, Problem = $"There's no requirement {c.Id}.", Take = false });
                continue;
            }
            var parts = new List<string>();
            if (c.Text is { Length: > 0 } t && t != r.Text) parts.Add($"Text: {t}");
            if (c.Target is { } tg && tg != r.Target) parts.Add($"Target: {(r.Target.Length > 0 ? r.Target : "—")} → {tg}");
            if (parts.Count == 0) continue;
            var id = r.Id;
            steps.Add(new AiStep
            {
                Kind = "Change requirement", Title = r.Identifier, Detail = string.Join(" · ", parts.Append(c.Why).Where(x => x.Length > 0)),
                Apply = des =>
                {
                    var x = des.Requirements.FirstOrDefault(q => q.Id == id);
                    if (x is null) return;
                    if (c.Text is { Length: > 0 } nt) x.Text = nt;
                    if (c.Target is { } ntg) x.Target = ntg;
                },
            });
        }

        foreach (var b in a.BomChanges)
        {
            var act = b.Action.Trim().ToLowerInvariant();
            var refs = KicadBom.SplitRefs(b.RefDes);
            var line = refs.Count == 0 ? null : d.Bom.FirstOrDefault(l => KicadBom.SplitRefs(l.RefDes).Intersect(refs, StringComparer.OrdinalIgnoreCase).Any());
            var what = string.Join(" ", new[] { b.Description, b.Mpn.Length > 0 ? $"({b.Manufacturer} {b.Mpn})".Replace("( ", "(") : "" }.Where(x => x.Length > 0));
            if (act == "add")
            {
                steps.Add(new AiStep
                {
                    Kind = "Add BOM line", Title = $"{b.RefDes} {what}".Trim(), Detail = $"Qty {b.Qty ?? Math.Max(1, refs.Count)}{(b.Why.Length > 0 ? " · " + b.Why : "")}",
                    Apply = des => des.Bom.Add(new BomLine { RefDes = b.RefDes.Trim(), Mpn = b.Mpn.Trim(), Manufacturer = b.Manufacturer.Trim(), Description = b.Description.Trim(), Qty = b.Qty ?? Math.Max(1, refs.Count), Notes = $"Suggested by AI: {b.Why}".Trim() }),
                });
            }
            else if (line is null)
            {
                steps.Add(new AiStep { Kind = act == "remove" ? "Remove BOM line" : "Change BOM line", Title = b.RefDes, Problem = $"No BOM line has {b.RefDes}.", Take = false });
            }
            else if (act == "remove")
            {
                var lid = line.Id;
                steps.Add(new AiStep { Kind = "Remove BOM line", Title = $"{line.RefDes} {line.Description}".Trim(), Detail = b.Why, Apply = des => des.Bom.RemoveAll(l => l.Id == lid) });
            }
            else
            {
                var lid = line.Id;
                var linked = line.PartId is not null;
                steps.Add(new AiStep
                {
                    Kind = "Change BOM line", Title = $"{line.RefDes}: {what}".Trim(),
                    Detail = string.Join(" · ", new[] { b.Qty is { } q && q != line.Qty ? $"Qty {line.Qty} → {q}" : "", linked && (b.Mpn.Length > 0 || b.Description.Length > 0) ? "unlinks the library part" : "", b.Why }.Where(x => x.Length > 0)),
                    Apply = des =>
                    {
                        var l = des.Bom.FirstOrDefault(x => x.Id == lid);
                        if (l is null) return;
                        if (b.Mpn.Length > 0 || b.Description.Length > 0)
                        {
                            l.PartId = null;
                            if (b.Mpn.Length > 0) l.Mpn = b.Mpn.Trim();
                            if (b.Manufacturer.Length > 0) l.Manufacturer = b.Manufacturer.Trim();
                            if (b.Description.Length > 0) l.Description = b.Description.Trim();
                        }
                        if (b.Qty is { } nq) l.Qty = nq;
                        l.Notes = $"{l.Notes} Changed by AI suggestion: {b.Why}".Trim();
                    },
                });
            }
        }

        var start = DateTime.Today;
        foreach (var t in a.Tasks.Where(t => t.Name.Trim().Length > 0))
        {
            var s = start;
            var e = start.AddDays(Math.Max(1, t.Days ?? 1));
            start = e;
            steps.Add(new AiStep
            {
                Kind = "New task", Title = t.Name.Trim(), Detail = $"{t.Days ?? 1} day{((t.Days ?? 1) == 1 ? "" : "s")}{(t.Owner.Length > 0 ? " · " + t.Owner : "")}",
                Apply = des => des.Tasks.Add(new DesignTask { Name = t.Name.Trim(), Owner = t.Owner.Trim(), Start = s, Due = e }),
            });
        }

        foreach (var n in a.Notes.Where(n => n.Body.Trim().Length > 0 || n.Title.Trim().Length > 0))
            steps.Add(new AiStep
            {
                Kind = "New research note", Title = n.Title.Trim().Length > 0 ? n.Title.Trim() : "AI note", Detail = n.Body.Length > 140 ? n.Body[..140] + "…" : n.Body,
                Apply = des => des.Notes.Add(new ResearchNote { Date = DateTime.Today, Title = n.Title.Trim().Length > 0 ? n.Title.Trim() : "AI note", Body = n.Body.Trim(), Tags = "ai" }),
            });

        return steps;
    }

    /// <summary>Applies the steps the person kept, and files the answer's summary as a research note. Returns how many were applied.</summary>
    public static int Apply(Design d, IEnumerable<AiStep> steps, AiAnswer a, AiTopic topic, string by)
    {
        var n = 0;
        foreach (var s in steps.Where(s => s.Take && s.Problem is null && s.Apply is not null)) { s.Apply!(d); n++; Ids.FillAll(d); }
        d.Notes.Add(new ResearchNote
        {
            Date = DateTime.Today, Title = $"AI help: {TopicLabel(topic)}", Tags = "ai",
            Body = $"{a.Summary}\n\nApplied {n} of {steps.Count()} suggestions{(by.Length > 0 ? $" ({by})" : "")}.".Trim(),
        });
        return n;
    }

    /// <summary>The requirements document AI suggestions go into, made on first use, so they're easy to review together.</summary>
    private static ReqNode AiDoc(Design d)
    {
        var doc = d.ReqNodes.FirstOrDefault(n => !n.IsFolder && n.Prefix == "AI");
        if (doc is not null) return doc;
        var id = d.ReqNodes.Select(n => n.Id).DefaultIfEmpty().Max() + 1;
        doc = new ReqNode { Id = id, Name = "Suggested by AI (to review)", Prefix = "AI", IsFolder = false, Sort = 99 };
        d.ReqNodes.Add(doc);
        return doc;
    }

    private static string Flat(string s) => Regex.Replace(s ?? "", @"\s+", " ").Trim();
    private static string Cell(string s) => Flat(s).Replace("|", "\\|");
}

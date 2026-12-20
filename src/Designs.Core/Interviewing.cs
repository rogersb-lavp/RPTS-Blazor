namespace Designs.Core;

/// <summary>One question in the "Create new requirement" wizard.</summary>
/// <param name="Shall">How an answer becomes a requirement: {noun} is what the thing is called, {answer} the answer.
/// Empty for steps that only gather information.</param>
/// <param name="Docs">Document prefixes to file the requirement under, best first.</param>
/// <param name="Method">The V&amp;V method it will most likely be verified by.</param>
/// <param name="Multi">Quick picks add to a list rather than replace the answer.</param>
/// <param name="EachLine">Every line of the answer is its own requirement, written as typed.</param>
public sealed record WizardStep(
    string Key, string Section, string Question, string Help,
    string[] Choices, string Shall, string[] Docs, string? Method = null,
    bool Multi = false, bool EachLine = false, string Placeholder = "");

/// <summary>A requirement the wizard proposes, which the person can edit, re-file or drop before it's created.</summary>
public sealed class DraftRequirement(WizardStep step, string answer, string text, int? docId, int? methodId)
{
    public WizardStep Step { get; } = step;
    public string Answer { get; } = answer;
    public int? MethodId { get; } = methodId;
    public string Text { get; set; } = text;
    public int? DocId { get; set; } = docId;
    public bool Keep { get; set; } = true;
}

public static class Interviewing
{
    public const string NounKey = "noun";

    public static readonly IReadOnlyList<WizardStep> Steps =
    [
        // ---- about it
        new(NounKey, "About it", "In a few words, what is being designed?",
            "This is how the requirements will name it: \"The camera module shall…\". Keep it short.",
            [], "", [], Placeholder: "e.g. camera module"),
        new("job", "About it", "What is its main job? What must it do for the person using it?",
            "Say it as an action. One sentence is plenty; more detail comes in later steps.",
            [], "The {noun} shall {answer}.", ["CUS", "SYS"], "Validation",
            Placeholder: "e.g. show the driver a clear picture of what is behind the vehicle"),
        new("where", "About it", "Who uses it, and where?",
            "Pick the closest, or describe it. The place decides a lot of later answers.",
            ["in a vehicle", "on a lab bench", "outdoors at a field site", "on a factory floor", "indoors in an office", "worn or carried by hand"],
            "The {noun} shall be suitable for use {answer}.", ["CUS", "SYS"], "Validation"),
        new("users", "About it", "Who will set it up and look after it?",
            "Their skill level decides how simple set-up, labels and controls must be.",
            ["installers with no special training", "trained technicians", "engineers in the lab", "the end user"],
            "The {noun} shall be installable and maintainable by {answer}.", ["CUS", "SYS"], "Validation"),

        // ---- quantity, cost, schedule
        new("qty", "Quantity, cost and schedule", "How many will be built?",
            "Quantity changes part choices, the board fab and how much test automation is worth it.",
            ["1 to 5 prototypes", "10 to 100 units", "100 to 1,000 units a year", "more than 1,000 units a year"],
            "The {noun} shall be designed for a build quantity of {answer}.", ["SYS"]),
        new("cost", "Quantity, cost and schedule", "What may one unit cost, in parts and assembly?",
            "A rough ceiling is fine. Leave it blank if cost isn't a limit.",
            ["$25", "$100", "$500", "$2,000"],
            "The unit cost of the {noun} shall not exceed {answer} at the build quantity.", ["SYS"], "HW Design Review"),
        new("when", "Quantity, cost and schedule", "When are the first working units needed?",
            "A date, a month or an event such as a field season.",
            [], "The first working units of the {noun} shall be delivered by {answer}.", ["CUS"],
            Placeholder: "e.g. 1 May 2027, before the spring field season"),

        // ---- power
        new("supply", "Power", "What will power it?",
            "The input range matters more than the nominal voltage.",
            ["a 12 V vehicle supply (9 V to 16 V)", "a 24 V industrial supply (18 V to 32 V)", "USB at 5 V", "a single Li-ion cell (3.0 V to 4.2 V)", "mains at 100 V to 240 V AC", "Power over Ethernet"],
            "The {noun} shall operate from {answer}.", ["PSU", "PWR", "IN", "ELE", "SYS"], "HW Test"),
        new("watts", "Power", "How much power may it draw at most?",
            "Set by the supply, the battery or heat in the enclosure.",
            ["0.5 W", "2 W", "5 W", "25 W"],
            "The {noun} shall draw no more than {answer} in normal operation.", ["PSU", "PWR", "SYS"], "HW Test"),
        new("battery", "Power", "If it runs on a battery, how long must one charge last?",
            "Skip this if it is always powered.",
            ["8 hours", "24 hours", "7 days", "1 year"],
            "The {noun} shall run for at least {answer} on one charge.", ["PSU", "PWR", "SYS"], "HW Test"),
        new("protect", "Power", "What must the power input survive?",
            "Pick all that apply. Vehicle and field supplies are rough.",
            ["reverse polarity", "load dump", "over-voltage", "ESD on every connector", "short circuits on its outputs"],
            "The {noun} shall survive {answer} without damage.", ["PSU", "PWR", "IN", "EMC", "SYS"], "HW Test", Multi: true),

        // ---- environment
        new("temp", "Environment", "What temperature must it work in?",
            "The air around it while running. Inside a car or a box in the sun is hotter than you'd think.",
            ["0 °C to 40 °C", "−20 °C to 60 °C", "−40 °C to 85 °C", "−40 °C to 105 °C"],
            "The {noun} shall operate from {answer} ambient.", ["ENV", "SYS"], "HW Test"),
        new("storage", "Environment", "What temperature must it survive switched off, in storage or shipping?",
            "", ["−20 °C to 70 °C", "−40 °C to 85 °C", "−40 °C to 105 °C"],
            "The {noun} shall survive storage from {answer}.", ["ENV", "SYS"], "HW Test"),
        new("seal", "Environment", "How well must it keep out water and dust?",
            "IP ratings: first digit dust, second water. IP67 survives a dunk; IP68 stays under.",
            ["IP20 (indoor, no protection)", "IP54 (splashes and dust)", "IP65 (water jets)", "IP67 (brief immersion)", "IP68 (continuous immersion)"],
            "The enclosure of the {noun} shall be sealed to {answer}.", ["MEC", "ENV", "SYS"], "HW Test"),
        new("shock", "Environment", "What knocks and shaking must it take?",
            "Pick all that apply.",
            ["vehicle vibration for its whole life", "a 1 m drop onto concrete", "shipping by parcel carrier", "pressure washing"],
            "The {noun} shall withstand {answer}.", ["MEC", "ENV", "SYS"], "HW Test", Multi: true),

        // ---- electronics and interfaces
        new("senses", "Electronics and interfaces", "What does it measure, sense or capture?",
            "List the quantities. Accuracy comes next.",
            [], "The {noun} shall measure {answer}.", ["ELE", "HW", "SYS"], "HW Test",
            Placeholder: "e.g. strain, temperature and battery voltage"),
        new("accuracy", "Electronics and interfaces", "How accurate or how fine must those measurements be?",
            "Give a number with units for each one if you can.",
            [], "Measurements by the {noun} shall be accurate to {answer}.", ["ELE", "HW", "SYS"], "HW Test",
            Placeholder: "e.g. ±0.5 °C, 1 µε resolution"),
        new("links", "Electronics and interfaces", "What does it talk to, and over what?",
            "Pick all that apply.",
            ["USB", "Ethernet", "CAN", "RS-485", "Bluetooth LE", "Wi-Fi", "LTE cellular", "analogue video"],
            "The {noun} shall communicate over {answer}.", ["ELE", "CON", "IF", "SYS"], "HW Test", Multi: true),
        new("status", "Electronics and interfaces", "How does a person see that it's working?",
            "", ["status LEDs", "a small display", "a phone app", "the host software only"],
            "The {noun} shall show its status by {answer}.", ["ELE", "FW", "SYS"], "HW Design Review", Multi: true),
        new("data", "Electronics and interfaces", "What must it record or keep, and for how long?",
            "Skip if it only passes data straight through.",
            [], "The {noun} shall store {answer}.", ["FW", "ELE", "SYS"], "SW Test",
            Placeholder: "e.g. 30 days of readings at one per minute"),

        // ---- mechanical
        new("size", "Mechanical", "How big may it be?",
            "The space it must fit, outside dimensions in mm.",
            [], "The {noun} shall fit within {answer}.", ["MEC", "PCB", "SYS"], "Inspection",
            Placeholder: "e.g. 60 × 40 × 25 mm"),
        new("weight", "Mechanical", "How heavy may it be?",
            "", ["50 g", "250 g", "1 kg"],
            "The {noun} shall weigh no more than {answer}.", ["MEC", "SYS"], "Inspection"),
        new("mount", "Mechanical", "How is it mounted?",
            "", ["two M4 screws", "a standard 35 mm DIN rail", "adhesive pad", "a bracket supplied with it", "it is not mounted"],
            "The {noun} shall mount by {answer}.", ["MEC", "SYS"], "Inspection"),
        new("connectors", "Mechanical", "What connectors or cables does it use?",
            "Sealed connectors matter for the IP rating.",
            ["a sealed automotive connector", "M12 circular connectors", "USB-C", "screw terminals", "a fixed cable"],
            "The {noun} shall connect through {answer}.", ["CON", "MEC", "SYS"], "Inspection", Multi: true),

        // ---- firmware
        new("boot", "Firmware", "How quickly must it be working after power-on?",
            "", ["500 ms", "2 s", "10 s"],
            "The {noun} shall be fully working within {answer} of power-on.", ["FW", "SW", "SYS"], "SW Test"),
        new("update", "Firmware", "How will its firmware be updated?",
            "", ["over USB by the user", "over the air", "at the factory only"],
            "The firmware of the {noun} shall be updatable {answer}.", ["FW", "SW", "SYS"], "SW Test"),

        // ---- compliance
        new("standards", "Compliance", "Which standards or rules must it meet?",
            "Pick all that apply. Ask if you're not sure; this is costly to find out late.",
            ["FCC Part 15 Class B", "CE marking", "ISO 16750 (road vehicles)", "CISPR 25 (vehicle EMC)", "IEC 62368-1 (safety)", "RoHS"],
            "The {noun} shall comply with {answer}.", ["EMC", "ENV", "SAF", "CES", "SYS"], "Inspection", Multi: true),

        // ---- test and life
        new("prodtest", "Test and life", "How will every unit be checked before it goes out?",
            "", ["by a powered functional test", "on a bed-of-nails fixture", "by programming and a self-test", "by visual inspection only"],
            "Each {noun} shall be checked {answer} before shipping.", ["TST", "MFG", "SYS"], "Inspection"),
        new("life", "Test and life", "How long must it last in service?",
            "", ["1 year", "5 years", "10 years", "15 years"],
            "The {noun} shall last at least {answer} in service.", ["SYS"], "Validation"),

        // ---- anything else
        new("more", "Anything else", "Anything else it must do, that the questions didn't cover?",
            "One requirement per line. Write each the way you'd want it read: \"The … shall …\".",
            [], "", ["SYS"], EachLine: true,
            Placeholder: "The camera shall mirror the image for rear-view use.\nThe housing shall be black."),
    ];

    public static WizardStep? Find(string key) => Steps.FirstOrDefault(s => s.Key == key);

    public static IEnumerable<string> Sections => Steps.Select(s => s.Section).Distinct();

    /// <summary>A sensible starting name: the design's name, lower-cased, without a leading article.</summary>
    public static string DefaultNoun(Design d)
    {
        var n = d.Name.Trim();
        if (n.Length == 0) return "unit";
        return char.ToLowerInvariant(n[0]) + n[1..];
    }

    /// <summary>Quick picks join as "a, b and c" in the sentence.</summary>
    public static string JoinList(string answer)
    {
        var parts = answer.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => p.Length > 0).ToList();
        return parts.Count <= 1 ? answer.Trim() : string.Join(", ", parts[..^1]) + " and " + parts[^1];
    }

    /// <summary>Toggles a quick pick in a comma-separated answer.</summary>
    public static string Toggle(string answer, string choice)
    {
        var parts = answer.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (parts.RemoveAll(p => p.Equals(choice, StringComparison.OrdinalIgnoreCase)) == 0) parts.Add(choice);
        return string.Join(", ", parts);
    }

    public static bool Has(string answer, string choice) =>
        answer.Split(',', StringSplitOptions.TrimEntries).Any(p => p.Equals(choice, StringComparison.OrdinalIgnoreCase));

    /// <summary>The requirement sentences an answer would make. Empty answers make none.</summary>
    public static List<string> Sentences(WizardStep step, string answer, string noun)
    {
        answer = answer.Trim();
        if (answer.Length == 0) return [];
        if (step.EachLine)
            return answer.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(Tidy).Where(l => l.Length > 1).ToList();
        if (step.Shall.Length == 0) return [];
        var a = step.Multi ? JoinList(answer) : answer.TrimEnd('.');
        var text = step.Shall.Replace("{noun}", noun.Trim().Length == 0 ? "unit" : noun.Trim()).Replace("{answer}", a);
        return [Tidy(text)];
    }

    private static string Tidy(string s)
    {
        s = s.Trim();
        if (s.Length == 0) return s;
        s = char.ToUpperInvariant(s[0]) + s[1..];
        return s.EndsWith('.') || s.EndsWith('?') || s.EndsWith('!') ? s : s + ".";
    }

    /// <summary>The document a step's requirements belong in: the first prefix this design has, else the first document.</summary>
    public static int? DocFor(Design d, WizardStep step)
    {
        var docs = Reqs.Docs(d);
        foreach (var p in step.Docs)
            if (docs.FirstOrDefault(x => x.Prefix.Equals(p, StringComparison.OrdinalIgnoreCase)) is { } hit) return hit.Id;
        return docs.FirstOrDefault()?.Id;
    }

    /// <summary>Everything the interview would create, ready to review.</summary>
    public static List<DraftRequirement> Drafts(Design d, Interview iv)
    {
        var noun = iv.Answers.FirstOrDefault(a => a.StepKey == NounKey)?.Answer ?? DefaultNoun(d);
        var list = new List<DraftRequirement>();
        foreach (var step in Steps)
        {
            var ans = iv.Answers.FirstOrDefault(a => a.StepKey == step.Key)?.Answer ?? "";
            var method = step.Method is null ? null : d.VvMethods.FirstOrDefault(m => m.Name.Equals(step.Method, StringComparison.OrdinalIgnoreCase))?.Id;
            foreach (var text in Sentences(step, ans, noun))
                list.Add(new DraftRequirement(step, step.EachLine ? text : ans, text, DocFor(d, step), method));
        }
        return list;
    }

    /// <summary>Records an answer with the question exactly as it was asked.</summary>
    public static void SetAnswer(Interview iv, WizardStep step, string answer)
    {
        var a = iv.Answers.FirstOrDefault(x => x.StepKey == step.Key);
        if (a is null) { a = new InterviewAnswer { StepKey = step.Key }; iv.Answers.Add(a); }
        a.Section = step.Section;
        a.Question = step.Question;
        a.Answer = answer;
    }

    /// <summary>True until the name step has been recorded at all (an emptied answer counts as recorded).</summary>
    public static bool Iv_NeedsNoun(Interview iv) => iv.Answers.All(a => a.StepKey != NounKey);

    public static string AnswerOf(Interview iv, string key) => iv.Answers.FirstOrDefault(a => a.StepKey == key)?.Answer ?? "";
}

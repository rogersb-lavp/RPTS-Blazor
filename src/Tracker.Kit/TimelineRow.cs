namespace Tracker.Kit;

/// <summary>One line on the kit's &lt;Timeline&gt;: a bar from Start to End, or a milestone diamond on Start.</summary>
public sealed record TimelineRow(string Label, string Sub, DateTime Start, DateTime End, double Pct = 0, bool Late = false, bool Milestone = false, bool Done = false);

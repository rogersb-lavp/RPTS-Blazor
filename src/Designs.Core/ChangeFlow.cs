namespace Designs.Core;

/// <summary>
/// How a change request moves, with sign-offs and a history:
/// Draft → (submit) In review → every sign-off approves → Approved → (release) Released.
/// One rejection makes it Rejected. Approved or Rejected can be reopened to Draft, which clears the sign-offs.
/// Every step is written to <see cref="ChangeRequest.History"/> with who did it and when.
/// </summary>
public static class ChangeFlow
{
    /// <summary>The sign-off a new change request starts with.</summary>
    public static List<SignOff> DefaultSignOffs() => [new SignOff { Role = "Engineering" }];

    public static void Log(ChangeRequest c, string by, string action, string detail = "", DateTime? at = null) =>
        c.History.Add(new AuditEntry { At = at ?? DateTime.Now, By = by, Action = action, Detail = detail });

    /// <summary>Who asked for the change: the person who submitted it last, else who created it.</summary>
    public static string Requester(ChangeRequest c) =>
        c.History.LastOrDefault(h => h.Action == "Submitted")?.By ?? c.History.FirstOrDefault(h => h.Action == "Created")?.By ?? "";

    /// <summary>Fields can be edited only while a request is a draft; after that, reopen it first.</summary>
    public static bool Editable(ChangeRequest c) => c.Status == ChangeStatus.Draft;

    public static string? Submit(ChangeRequest c, string by, DateTime? at = null)
    {
        if (c.Status != ChangeStatus.Draft) return $"{c.Number} is {c.Status}; only a draft can be submitted.";
        if (string.IsNullOrWhiteSpace(c.Reason)) return "Say what changes and why before submitting.";
        if (string.IsNullOrWhiteSpace(c.ToRev)) return "Fill in the revision it changes to.";
        if (c.SignOffs.Count == 0) return "Add at least one sign-off before submitting.";
        if (c.SignOffs.Any(s => string.IsNullOrWhiteSpace(s.Role))) return "Give every sign-off a role.";
        foreach (var s in c.SignOffs) { s.Decision = SignOffDecision.Pending; s.SignedBy = ""; s.SignedAt = null; s.Comment = ""; }
        c.Status = ChangeStatus.InReview;
        Log(c, by, "Submitted", $"{c.FromRev} → {c.ToRev}: {c.Reason.Trim()} · needs {string.Join(", ", c.SignOffs.Select(Describe))}", at);
        return null;
    }

    /// <summary>Whether <paramref name="by"/> may sign this sign-off now, and if not, why.</summary>
    public static string? CanSign(ChangeRequest c, SignOff s, string by)
    {
        if (c.Status != ChangeStatus.InReview) return $"{c.Number} is {c.Status}; sign-offs happen while it is In review.";
        if (s.Decision != SignOffDecision.Pending) return $"{s.Role} is already {s.Decision.ToLowerInvariant()} by {s.SignedBy}.";
        if (s.Approver.Length > 0 && !s.Approver.Equals(by, StringComparison.OrdinalIgnoreCase))
            return $"Only {s.Approver} can sign for {s.Role}.";
        if (s.Approver.Length == 0 && Requester(c).Equals(by, StringComparison.OrdinalIgnoreCase))
            return "The person who submitted a change can't approve it themselves. Name an approver, or have someone else sign.";
        if (c.SignOffs.Any(o => o != s && o.SignedBy.Equals(by, StringComparison.OrdinalIgnoreCase)))
            return "You've already signed one role on this change; each role needs a different person.";
        return null;
    }

    public static string? Sign(ChangeRequest c, SignOff s, string by, bool approve, string comment, DateTime? at = null)
    {
        if (CanSign(c, s, by) is { } why) return why;
        if (!approve && string.IsNullOrWhiteSpace(comment)) return "Say why you're rejecting it.";
        var when = at ?? DateTime.Now;
        s.Decision = approve ? SignOffDecision.Approved : SignOffDecision.Rejected;
        s.SignedBy = by;
        s.SignedAt = when;
        s.Comment = comment.Trim();
        Log(c, by, approve ? "Signed" : "Rejected", $"{s.Role}{(s.Comment.Length > 0 ? ": " + s.Comment : "")}", when);
        if (!approve)
        {
            c.Status = ChangeStatus.Rejected;
            Log(c, by, "Status", $"Rejected by {s.Role}", when);
        }
        else if (c.SignOffs.All(o => o.Decision == SignOffDecision.Approved))
        {
            c.Status = ChangeStatus.Approved;
            Log(c, by, "Status", "Approved: every sign-off approved", when);
        }
        return null;
    }

    public static string? Reopen(ChangeRequest c, string by, string reason, DateTime? at = null)
    {
        if (c.Status is not (ChangeStatus.Approved or ChangeStatus.Rejected or ChangeStatus.InReview))
            return $"{c.Number} is {c.Status}; only one in review, approved or rejected can be reopened.";
        if (string.IsNullOrWhiteSpace(reason)) return "Say why it's being reopened.";
        foreach (var s in c.SignOffs) { s.Decision = SignOffDecision.Pending; s.SignedBy = ""; s.SignedAt = null; s.Comment = ""; }
        var was = c.Status;
        c.Status = ChangeStatus.Draft;
        Log(c, by, "Reopened", $"was {was}: {reason.Trim()}", at);
        return null;
    }

    /// <summary>"Engineering (Jane Doe)" or just "Engineering".</summary>
    public static string Describe(SignOff s) => s.Approver.Length > 0 ? $"{s.Role} ({s.Approver})" : s.Role;

    /// <summary>"1 of 2 signed".</summary>
    public static string Progress(ChangeRequest c) => c.SignOffs.Count == 0 ? "" :
        $"{c.SignOffs.Count(s => s.Decision == SignOffDecision.Approved)} of {c.SignOffs.Count} signed";
}

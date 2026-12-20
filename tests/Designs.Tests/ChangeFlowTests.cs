using Designs.Core;

namespace Designs.Tests;

public class ChangeFlowTests
{
    private static ChangeRequest Cr(params SignOff[] s)
    {
        var c = new ChangeRequest { Number = "CR-0001", FromRev = "A", ToRev = "B", Reason = "Swap the LDO", SignOffs = [.. s] };
        ChangeFlow.Log(c, "Brad Rogers", "Created");
        return c;
    }

    [Fact]
    public void Approved_only_after_every_sign_off()
    {
        var c = Cr(new SignOff { Role = "Engineering" }, new SignOff { Role = "Test", Approver = "Ana Ruiz" });
        Assert.Null(ChangeFlow.Submit(c, "Brad Rogers"));
        Assert.Equal(ChangeStatus.InReview, c.Status);

        Assert.Null(ChangeFlow.Sign(c, c.SignOffs[0], "Joe Crabtree", true, "Looks right"));
        Assert.Equal(ChangeStatus.InReview, c.Status);
        Assert.Equal("1 of 2 signed", ChangeFlow.Progress(c));

        Assert.Null(ChangeFlow.Sign(c, c.SignOffs[1], "Ana Ruiz", true, ""));
        Assert.Equal(ChangeStatus.Approved, c.Status);
        Assert.Equal(["Created", "Submitted", "Signed", "Signed", "Status"], c.History.Select(h => h.Action));
        Assert.Equal("Ana Ruiz", c.SignOffs[1].SignedBy);
        Assert.NotNull(c.SignOffs[1].SignedAt);
    }

    [Fact]
    public void Requester_cannot_approve_their_own_change()
    {
        var c = Cr(new SignOff { Role = "Engineering" });
        ChangeFlow.Submit(c, "Brad Rogers");
        Assert.Contains("can't approve it themselves", ChangeFlow.Sign(c, c.SignOffs[0], "Brad Rogers", true, ""));
        Assert.Equal(ChangeStatus.InReview, c.Status);
    }

    [Fact]
    public void Named_approver_only_and_one_role_per_person()
    {
        var c = Cr(new SignOff { Role = "Test", Approver = "Ana Ruiz" }, new SignOff { Role = "Engineering" });
        ChangeFlow.Submit(c, "Brad Rogers");
        Assert.Contains("Only Ana Ruiz", ChangeFlow.Sign(c, c.SignOffs[0], "Joe Crabtree", true, ""));
        Assert.Null(ChangeFlow.Sign(c, c.SignOffs[0], "ana ruiz", true, ""));
        Assert.Contains("already signed one role", ChangeFlow.Sign(c, c.SignOffs[1], "Ana Ruiz", true, ""));
    }

    [Fact]
    public void A_rejection_needs_a_reason_and_rejects_the_change()
    {
        var c = Cr(new SignOff { Role = "Engineering" }, new SignOff { Role = "Test" });
        ChangeFlow.Submit(c, "Brad Rogers");
        Assert.Contains("why", ChangeFlow.Sign(c, c.SignOffs[0], "Joe Crabtree", false, " "));
        Assert.Null(ChangeFlow.Sign(c, c.SignOffs[0], "Joe Crabtree", false, "Thermal pad too small"));
        Assert.Equal(ChangeStatus.Rejected, c.Status);
        Assert.Contains("In review", ChangeFlow.Sign(c, c.SignOffs[1], "Ana Ruiz", true, ""));
    }

    [Fact]
    public void Reopen_clears_sign_offs_and_keeps_the_history()
    {
        var c = Cr(new SignOff { Role = "Engineering" });
        ChangeFlow.Submit(c, "Brad Rogers");
        ChangeFlow.Sign(c, c.SignOffs[0], "Joe Crabtree", true, "");
        Assert.Equal(ChangeStatus.Approved, c.Status);
        Assert.Contains("why", ChangeFlow.Reopen(c, "Brad Rogers", ""));
        Assert.Null(ChangeFlow.Reopen(c, "Brad Rogers", "Part went obsolete"));
        Assert.Equal(ChangeStatus.Draft, c.Status);
        Assert.Equal(SignOffDecision.Pending, c.SignOffs[0].Decision);
        Assert.Equal("", c.SignOffs[0].SignedBy);
        Assert.Equal(["Created", "Submitted", "Signed", "Status", "Reopened"], c.History.Select(h => h.Action));
        Assert.Equal("Reopened", c.History[^1].Action);
    }

    [Fact]
    public void Submit_checks_the_basics()
    {
        Assert.Contains("at least one sign-off", ChangeFlow.Submit(Cr(), "Brad Rogers"));
        var c = Cr(new SignOff { Role = "Engineering" });
        c.Reason = "";
        Assert.Contains("what changes", ChangeFlow.Submit(c, "Brad Rogers"));
        c.Reason = "x"; c.ToRev = "";
        Assert.Contains("revision", ChangeFlow.Submit(c, "Brad Rogers"));
        Assert.Contains("only a draft", ChangeFlow.Submit(new ChangeRequest { Status = ChangeStatus.Approved }, "Brad Rogers"));
    }

    [Fact]
    public void Release_marks_it_released_and_logs_who()
    {
        var d = new Design { Revision = "B" };
        var c = Cr(new SignOff { Role = "Engineering" });
        c.Status = ChangeStatus.Approved;
        d.Changes.Add(c);
        Releasing.Advance(d, c, "Brad Rogers");
        Assert.Equal(ChangeStatus.Released, c.Status);
        Assert.Equal("C", d.Revision);
        Assert.Equal(("Released", "Brad Rogers", "Rev B released"), (c.History[^1].Action, c.History[^1].By, c.History[^1].Detail));
    }

    [Fact]
    public void A_change_saved_before_sign_offs_existed_still_loads()
    {
        var json = "{\"Id\":1,\"Number\":\"CR-1\",\"FromRev\":\"A\",\"ToRev\":\"B\",\"Reason\":\"x\",\"Status\":\"Approved\"}";
        var c = System.Text.Json.JsonSerializer.Deserialize<ChangeRequest>(json)!;
        Assert.Empty(c.SignOffs);
        Assert.Empty(c.History);
        Assert.Equal(ChangeStatus.Approved, c.Status);
    }
}

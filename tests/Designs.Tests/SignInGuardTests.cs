using System.Net;
using Tracker.Kit.Auth;

namespace Designs.Tests;

public class SignInGuardTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 22, 8, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private static readonly IPAddress A = IPAddress.Parse("203.0.113.5"), B = IPAddress.Parse("203.0.113.6");

    [Fact]
    public void Locks_one_address_after_five_tries_then_lets_it_back()
    {
        var c = new Clock(); var g = new SignInGuard(c);
        for (var i = 0; i < 5; i++) Assert.True(g.TryBegin(A));
        Assert.False(g.TryBegin(A));
        Assert.True(g.TryBegin(B));                       // someone else isn't affected
        c.Now += TimeSpan.FromMinutes(14); Assert.False(g.TryBegin(A));
        c.Now += TimeSpan.FromMinutes(2); Assert.True(g.TryBegin(A));   // the blocked try didn't extend the wait
    }

    [Fact]
    public void A_right_password_clears_the_count()
    {
        var g = new SignInGuard(new Clock());
        for (var i = 0; i < 4; i++) g.TryBegin(A);
        g.Succeeded(A);
        for (var i = 0; i < 5; i++) Assert.True(g.TryBegin(A));
    }

    [Fact]
    public void Many_tries_at_once_cannot_slip_through()
    {
        var g = new SignInGuard(new Clock()); var ok = 0;
        Parallel.For(0, 200, _ => { if (g.TryBegin(A)) Interlocked.Increment(ref ok); });
        Assert.Equal(5, ok);
    }

    [Fact]
    public void One_ipv6_network_counts_as_one_address()
    {
        var g = new SignInGuard(new Clock());
        for (var i = 1; i <= 5; i++) g.TryBegin(IPAddress.Parse($"2001:db8:1:2::{i}"));
        Assert.False(g.TryBegin(IPAddress.Parse("2001:db8:1:2::99")));
        Assert.True(g.TryBegin(IPAddress.Parse("2001:db8:1:3::1")));
    }
}

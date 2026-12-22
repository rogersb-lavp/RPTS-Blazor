using System.Collections.Concurrent;
using System.Net;

namespace Tracker.Kit.Auth;

/// <summary>
/// Slows down password guessing: after <see cref="MaxTries"/> wrong tries from one network address,
/// that address must wait <see cref="Wait"/>. Kept in memory, so a restart clears it.
/// It locks the address, not the account, so a stranger can't lock the owner out.
/// </summary>
public sealed class SignInGuard(TimeProvider clock)
{
    public const int MaxTries = 5;
    public static readonly TimeSpan Wait = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, Entry> _tries = new();
    private sealed record Entry(int Count, DateTimeOffset Until);

    /// <summary>
    /// Counts a try before the password is checked, so many tries sent at once can't slip through together.
    /// False when this address has used up its tries.
    /// </summary>
    public bool TryBegin(IPAddress? address)
    {
        var now = clock.GetUtcNow();
        if (_tries.Count > 5000)
            foreach (var old in _tries.Where(x => x.Value.Until <= now)) _tries.TryRemove(old);
        var e = _tries.AddOrUpdate(Key(address),
            _ => new Entry(1, now + Wait),
            (_, x) => x.Until <= now ? new Entry(1, now + Wait)
                : x.Count > MaxTries ? x                       // already locked: the wait isn't extended
                : new Entry(x.Count + 1, now + Wait));
        return e.Count <= MaxTries;
    }

    /// <summary>A right password clears the count.</summary>
    public void Succeeded(IPAddress? address) => _tries.TryRemove(Key(address), out _);

    /// <summary>One IPv6 customer owns a whole /64, so count that as one address.</summary>
    private static string Key(IPAddress? a)
    {
        if (a is null) return "unknown";
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
        return a.GetAddressBytes() is { Length: 16 } b ? Convert.ToHexString(b, 0, 8) : a.ToString();
    }
}

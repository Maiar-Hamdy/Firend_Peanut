using FriendPeanut.Application.Ports.Identity;

namespace FriendPeanut.Infrastructure.Time;

/// <summary>Server-side UTC clock (API §1: the server supplies time).</summary>
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

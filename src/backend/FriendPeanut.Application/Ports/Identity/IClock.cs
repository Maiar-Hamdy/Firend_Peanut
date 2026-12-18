namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Server time source; the server supplies time, client timestamps are diagnostic only (API §1).</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

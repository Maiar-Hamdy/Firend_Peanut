namespace FriendPeanut.Application.Common.Transactions;

/// <summary>
/// Raised by infrastructure when a unit-of-work commit loses an optimistic
/// concurrency race (the row changed since it was read). The Application
/// layer retries the bounded operation against fresh state; persistence
/// exception types never leak across this boundary.
/// </summary>
public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
}

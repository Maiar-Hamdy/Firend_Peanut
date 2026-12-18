using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using Microsoft.AspNetCore.Identity;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>
/// Production <see cref="IPasswordVerifier"/> backed by ASP.NET Core Identity
/// <see cref="PasswordHasher{TUser}"/> (BACKEND §5). Hashes are salted and
/// one-way; plaintext passwords are never stored. Malformed stored hashes
/// verify as <c>false</c> instead of throwing (D5).
/// </summary>
public sealed class PasswordHasherVerifier : IPasswordVerifier
{
    // Dummy account + hash for timing equalization (D4). The dummy password
    // is random per process and discarded immediately: the hash is a valid
    // PasswordHasher value belonging to no account and to no usable credential.
    private static readonly User DummyUser = new(Guid.Empty, "__dummy__", "not-a-real-hash");
    private static readonly string DummyHash =
        new PasswordHasher<User>().HashPassword(DummyUser, Guid.NewGuid().ToString());

    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(string password) => _hasher.HashPassword(DummyUser, password);

    public bool VerifyPassword(User user, string hashedPassword, string providedPassword)
    {
        try
        {
            return _hasher.VerifyHashedPassword(user, hashedPassword, providedPassword)
                   != PasswordVerificationResult.Failed;
        }
        catch (Exception exception) when (exception is FormatException or InvalidOperationException)
        {
            // Corrupt/foreign hash material in storage: treat as a failed
            // verification, never let parser exceptions escape (D5).
            return false;
        }
    }

    public bool VerifyDummyPassword(string providedPassword)
    {
        // Result is intentionally discarded by callers; this performs the
        // same hashing work as a genuine verification and always fails.
        _ = VerifyPassword(DummyUser, DummyHash, providedPassword);
        return false;
    }
}

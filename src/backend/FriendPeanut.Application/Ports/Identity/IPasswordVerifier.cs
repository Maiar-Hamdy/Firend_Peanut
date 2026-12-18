using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>
/// Password hashing/verification port. The production implementation uses
/// ASP.NET Core Identity <c>PasswordHasher</c> (BACKEND §5); plaintext
/// passwords are never stored or logged.
/// </summary>
public interface IPasswordVerifier
{
    string HashPassword(string password);

    bool VerifyPassword(User user, string hashedPassword, string providedPassword);

    /// <summary>
    /// Performs a real verification against a valid-format dummy hash that
    /// belongs to no account, so unknown/disabled/locked attempts cost the
    /// same hashing work as a genuine wrong-password check (mitigates
    /// account-enumeration timing; does not make timing identical).
    /// The result is always <c>false</c> and must be ignored by callers.
    /// </summary>
    bool VerifyDummyPassword(string providedPassword);
}

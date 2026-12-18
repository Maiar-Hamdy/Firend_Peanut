using System.Security.Cryptography;
using System.Text;
using FriendPeanut.Application.Ports.Identity;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>
/// Opaque-token generation (AUTH-03): 32 random bytes, base64url-encoded.
/// Storage format is the SHA-256 hex hash of the token; plaintext tokens
/// exist only in the issuing response.
/// </summary>
public sealed class AuthTokenGenerator : ITokenGenerator
{
    public string NewOpaqueToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>
/// Opaque token generation + hashing (AUTH-03). Tokens are random opaque
/// bearer strings; only their hashes are ever persisted. Hash format is an
/// Infrastructure implementation detail and intentionally unspecified here.
/// </summary>
public interface ITokenGenerator
{
    string NewOpaqueToken();

    string HashToken(string token);
}

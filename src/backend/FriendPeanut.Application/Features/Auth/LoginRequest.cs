namespace FriendPeanut.Application.Features.Auth;

/// <summary>
/// AUTH-01 login input: credentials plus the enrolled-device proof presented
/// at login (API §3). The proof is opaque here; its mechanism is AUTH-06/I-4.
/// </summary>
public sealed record LoginRequest(string Login, string Password, string? DeviceProof);

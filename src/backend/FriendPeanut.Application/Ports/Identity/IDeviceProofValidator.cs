using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>
/// Validates the enrolled-device proof presented at login (API §3:
/// credentials + enrolled device proof).
///
/// BLOCKED boundary: the proof mechanism beyond the device-certificate
/// fingerprint is unresolved (IDENTITY_PROTOCOL I-4, owner Emad + Yousef;
/// enrollment itself is AUTH-06). The production adapter therefore fails
/// closed until AUTH-06 lands — see Infrastructure's fail-closed validator.
/// </summary>
public interface IDeviceProofValidator
{
    Task<bool> IsValidAsync(User user, string? deviceProof, CancellationToken cancellationToken);
}

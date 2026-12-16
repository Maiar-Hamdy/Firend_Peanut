using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>
/// Placeholder production <see cref="IDeviceProofValidator"/> that fails
/// closed. Device enrollment and the proof mechanism are AUTH-06 / OPEN I-4
/// (owner Emad + Yousef) and are not implemented yet; until they are, no
/// login may succeed without a validated enrolled-device proof, and this
/// adapter truthfully reports "not valid" instead of pretending to verify.
/// Replace this registration when AUTH-06 lands — never weaken it to always-true.
/// </summary>
public sealed class FailClosedDeviceProofValidator : IDeviceProofValidator
{
    public Task<bool> IsValidAsync(User user, string? deviceProof, CancellationToken cancellationToken) =>
        Task.FromResult(false);
}

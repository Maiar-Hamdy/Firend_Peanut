using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Infrastructure.Support;

/// <summary>
/// Fail-closed step-up validator (SUP-11) until AUTH-02 lands: privileged
/// support operations cannot proceed without recent MFA, and MFA itself is
/// blocked on decision I-3. Never weaken to always-true.
/// </summary>
public sealed class FailClosedMfaStepUpValidator : IMfaStepUpValidator
{
    public bool IsSatisfied(User user) => false;
}

/// <summary>
/// Production operations gateway placeholder (SUP-05): honestly reports
/// unavailable until the Operations Broker host and Yousef-owned OS/VPN
/// adapters exist (O-P2/O-P6). Jobs record this outcome; nothing is simulated.
/// </summary>
public sealed class UnavailableOperationsGateway : IOperationsGateway
{
    public Task<GatewaySubmission> SubmitAsync(OperationsJob job, CancellationToken cancellationToken) =>
        Task.FromResult(new GatewaySubmission(
            GatewaySubmissionStatus.Unavailable, "OPERATIONS_ADAPTER_UNAVAILABLE"));
}

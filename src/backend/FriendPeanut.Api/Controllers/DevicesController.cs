using System.Security.Claims;
using FriendPeanut.Api.Middleware;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Devices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Device enrollment lifecycle endpoints (AUTH-06).
/// </summary>
[ApiController]
[Route("api/v1/devices")]
[Authorize]
public sealed class DevicesController(DeviceEnrollmentService deviceService) : ControllerBase
{
    public sealed record RequestEnrollmentBody(
        string PublicFingerprint,
        DateTimeOffset CertificateExpiresAtUtc,
        string? Label);

    [HttpPost("enroll")]
    public async Task<IActionResult> RequestEnrollment([FromBody] RequestEnrollmentBody body, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(body.PublicFingerprint))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid Request",
                detail: "PublicFingerprint is required.");
        }

        var deviceId = await deviceService.RequestEnrollmentAsync(
            callerId,
            body.PublicFingerprint,
            body.CertificateExpiresAtUtc,
            body.Label,
            GetCorrelationId(),
            ct);

        return Created($"/api/v1/support/devices/{deviceId}", new { id = deviceId, status = "Pending" });
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.SupportDevicesManage)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await deviceService.ApproveAsync(callerId, id, GetCorrelationId(), ct);
        return MapOutcome(outcome);
    }

    [HttpPost("{id:guid}/revoke")]
    [Authorize(Policy = PermissionCatalog.SupportDevicesManage)]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await deviceService.RevokeAsync(callerId, id, GetCorrelationId(), ct);
        return MapOutcome(outcome);
    }

    private IActionResult MapOutcome(DeviceOutcome outcome) => outcome switch
    {
        DeviceOutcome.Done => NoContent(),
        DeviceOutcome.Forbidden => Forbid(),
        DeviceOutcome.NotFound => NotFound(),
        DeviceOutcome.NotActionable => Conflict(new { code = "NOT_ACTIONABLE", detail = "Device state does not allow this action." }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };

    private bool TryGetCallerId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out userId) && userId != Guid.Empty;
    }

    private string GetCorrelationId() =>
        HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value)
            ? value?.ToString() ?? HttpContext.TraceIdentifier
            : HttpContext.TraceIdentifier;
}

using System.Security.Claims;
using FriendPeanut.Api.Middleware;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Admin;
using FriendPeanut.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// User and resource-grant administration endpoints (AUTH-08).
/// </summary>
[ApiController]
[Route("api/v1/admin")]
[Authorize]
public sealed class AdminUsersController(AdminUserService adminUserService) : ControllerBase
{
    public sealed record SetActiveRequest(bool IsActive);
    public sealed record SetProfileRequest(AccessProfile AccessProfile);
    public sealed record SetRemoteEligibleRequest(bool RemoteEligible);
    public sealed record AddGrantRequest(
        Guid? SubjectUserId,
        Guid? SubjectRoleId,
        ResourceDimension Dimension,
        Guid ResourceId,
        string PermissionName);

    [HttpPost("users")]
    [Authorize(Policy = PermissionCatalog.AdminUsersManage)]
    public async Task<IActionResult> CreateUser(
        [FromBody] AdminUserService.CreateUserCommand command,
        CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var (outcome, userId) = await adminUserService.CreateUserAsync(callerId, command, GetCorrelationId(), ct);
        return outcome switch
        {
            AdminOutcome.Done when userId is not null => Created($"/api/v1/admin/users/{userId}", new { id = userId }),
            _ => MapOutcome(outcome)
        };
    }

    [HttpPatch("users/{id:guid}/active")]
    [Authorize(Policy = PermissionCatalog.AdminUsersManage)]
    public async Task<IActionResult> SetActive(Guid id, [FromBody] SetActiveRequest request, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await adminUserService.SetActiveAsync(callerId, id, request.IsActive, GetCorrelationId(), ct);
        return outcome == AdminOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPatch("users/{id:guid}/profile")]
    [Authorize(Policy = PermissionCatalog.AdminUsersManage)]
    public async Task<IActionResult> SetProfile(Guid id, [FromBody] SetProfileRequest request, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await adminUserService.SetProfileAsync(callerId, id, request.AccessProfile, GetCorrelationId(), ct);
        return outcome == AdminOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPatch("users/{id:guid}/remote-eligible")]
    [Authorize(Policy = PermissionCatalog.AdminUsersManage)]
    public async Task<IActionResult> SetRemoteEligible(
        Guid id,
        [FromBody] SetRemoteEligibleRequest request,
        CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await adminUserService.SetRemoteEligibleAsync(
            callerId, id, request.RemoteEligible, GetCorrelationId(), ct);
        return outcome == AdminOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPost("grants")]
    [Authorize(Policy = PermissionCatalog.AdminGrantsManage)]
    public async Task<IActionResult> AddGrant([FromBody] AddGrantRequest request, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await adminUserService.AddGrantAsync(
            callerId,
            request.SubjectUserId,
            request.SubjectRoleId,
            request.Dimension,
            request.ResourceId,
            request.PermissionName,
            GetCorrelationId(),
            ct);

        return outcome == AdminOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpDelete("grants/{grantId:guid}")]
    [Authorize(Policy = PermissionCatalog.AdminGrantsManage)]
    public async Task<IActionResult> RemoveGrant(Guid grantId, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId))
            return Unauthorized();

        var outcome = await adminUserService.RemoveGrantAsync(callerId, grantId, GetCorrelationId(), ct);
        return outcome == AdminOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    private IActionResult MapOutcome(AdminOutcome outcome) => outcome switch
    {
        AdminOutcome.Forbidden => Forbid(),
        AdminOutcome.NotFound => NotFound(),
        AdminOutcome.Conflict => Conflict(new { code = "CONFLICT", detail = "A conflicting record already exists." }),
        AdminOutcome.LastOwnerProtected => Conflict(new
        {
            code = "LAST_OWNER_PROTECTED",
            detail = "Cannot deactivate or demote the last active BusinessAdmin."
        }),
        AdminOutcome.ValidationFailed => BadRequest(new { code = "VALIDATION_FAILED", detail = "Request validation failed." }),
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

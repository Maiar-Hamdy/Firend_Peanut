using System;
using System.IO;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Reports;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers.Canonical;

public sealed record CreateExportJobRequest(string ReportType, string? FiltersJson);

public sealed record ExportJobStatusDto(Guid Id, Guid OwnerUserId, string ReportType, string Status, string? FileUrl, DateTime CreatedAtUtc, DateTime? ExpiresAtUtc);

[ApiController]
[Route("exports")]
[Route("api/v1/exports")]
[Authorize]
[Authorize(Policy = PermissionCatalog.ReportsExport)]
public sealed class CanonicalExportsController : ControllerBase
{
    private readonly RequestExportHandler _requestExportHandler;
    private readonly IExportJobWorkStore _workStore;

    public CanonicalExportsController(RequestExportHandler requestExportHandler, IExportJobWorkStore workStore)
    {
        _requestExportHandler = requestExportHandler ?? throw new ArgumentNullException(nameof(requestExportHandler));
        _workStore = workStore ?? throw new ArgumentNullException(nameof(workStore));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ExportJobDto), 202)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateExportJobRequest request, CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.ReportType))
            return Problem(detail: "reportType is required.", statusCode: 400, title: "Invalid export request");

        if (!TryGetUserId(out var userId))
            return Problem(detail: "Authenticated user id is missing.", statusCode: 401, title: "Unauthorized");

        try
        {
            var result = await _requestExportHandler.HandleAsync(
                new RequestExportCommand(userId, request.ReportType.Trim(), request.FiltersJson ?? "{}"),
                ct);

            return AcceptedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, title: "Export request rejected");
        }
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ExportJobStatusDto), 200)]
    public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken ct)
    {
        var job = await _workStore.GetByIdAsync(id, ct);
        if (job is null)
            return NotFound();

        if (!CanAccessJob(job.OwnerUserId))
            return Forbid();

        return Ok(ToDto(job));
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel([FromRoute] Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Problem(detail: "Authenticated user id is missing.", statusCode: 401, title: "Unauthorized");

        var job = await _workStore.GetByIdAsync(id, ct);
        if (job is null)
            return NotFound();

        if (!CanAccessJob(job.OwnerUserId))
            return Forbid();

        var cancelled = await _workStore.CancelAsync(id, userId, IsPrivileged(), ct);
        if (!cancelled)
        {
            var latest = await _workStore.GetByIdAsync(id, ct);
            var status = latest?.Status ?? "Unknown";
            return Problem(
                detail: $"Export job cannot be cancelled in status '{status}'. Only pending jobs can be cancelled.",
                statusCode: 409,
                title: "Export cannot be cancelled");
        }

        var updated = await _workStore.GetByIdAsync(id, ct);
        return Ok(updated is null ? null : ToDto(updated));
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download([FromRoute] Guid id, CancellationToken ct)
    {
        var job = await _workStore.GetByIdAsync(id, ct);
        if (job is null)
            return NotFound();

        if (!CanAccessJob(job.OwnerUserId))
            return Forbid();

        if (!string.Equals(job.Status, "Completed", StringComparison.OrdinalIgnoreCase))
        {
            return Problem(
                detail: $"Export job is not ready for download. Current status: '{job.Status}'.",
                statusCode: 409,
                title: "Export not ready");
        }

        if (string.IsNullOrWhiteSpace(job.FileUrl))
        {
            return Problem(
                detail: "Export job completed without an artifact location. The worker must store an artifact path or content.",
                statusCode: 409,
                title: "Export artifact missing");
        }

        // The worker stores artifacts as a local file path (json). Serve it as a download.
        if (System.IO.File.Exists(job.FileUrl))
        {
            var bytes = await System.IO.File.ReadAllBytesAsync(job.FileUrl, ct);
            var fileName = Path.GetFileName(job.FileUrl);
            var contentType = GuessContentType(fileName);
            return File(bytes, contentType, fileName);
        }

        // Support data URL / inline json payload if stored as such.
        if (job.FileUrl.StartsWith("{", StringComparison.Ordinal) || job.FileUrl.StartsWith("[", StringComparison.Ordinal))
        {
            var bytes = Encoding.UTF8.GetBytes(job.FileUrl);
            var fileName = $"export-{job.Id:N}.json";
            return File(bytes, "application/json", fileName);
        }

        return Problem(
            detail: "Export artifact location exists but the file is not accessible. Ensure the export worker and API share the same storage location.",
            statusCode: 409,
            title: "Export artifact unavailable");
    }

    private bool TryGetUserId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out userId);
    }

    private bool CanAccessJob(Guid ownerUserId)
    {
        if (IsPrivileged()) return true;
        return TryGetUserId(out var userId) && userId == ownerUserId;
    }

    private bool IsPrivileged()
    {
        // Reports export permission is already required; treat admin grants as privileged for cross-user access.
        return User.IsInRole("Admin") || User.HasClaim("permission", "admin.users.manage");
    }

    private static ExportJobStatusDto ToDto(FriendPeanut.Domain.Reports.ExportJob job)
        => new(job.Id, job.OwnerUserId, job.ReportType, job.Status, job.FileUrl, job.CreatedAtUtc, job.ExpiresAtUtc);

    private static string GuessContentType(string fileName)
    {
        var ext = Path.GetExtension(fileName);
        return ext.ToLowerInvariant() switch
        {
            ".json" => "application/json",
            ".csv" => "text/csv",
            ".txt" => "text/plain",
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            _ => "application/octet-stream"
        };
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Reports;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Api.BackgroundServices;

public sealed class ExportJobWorkStore : IExportJobWorkStore
{
    private readonly FriendPeanutDbContext _db;
    private readonly ILogger<ExportJobWorkStore> _logger;

    public ExportJobWorkStore(FriendPeanutDbContext db, ILogger<ExportJobWorkStore> logger)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyList<ExportJobWorkItem>> ClaimPendingAsync(int batchSize, CancellationToken ct)
    {
        if (batchSize <= 0) batchSize = 10;

        var now = DateTime.UtcNow;
        var pending = await _db.Set<ExportJob>()
            .Where(j => j.Status == "Pending")
            .Where(j => j.ExpiresAtUtc == null || j.ExpiresAtUtc > now)
            .OrderBy(j => j.CreatedAtUtc)
            .Take(batchSize)
            .ToListAsync(ct);

        if (pending.Count == 0)
            return Array.Empty<ExportJobWorkItem>();

        foreach (var job in pending)
        {
            job.MarkProcessing();
        }

        await _db.SaveChangesAsync(ct);

        return pending.Select(j => new ExportJobWorkItem(j.Id, j.OwnerUserId, j.ReportType)).ToList();
    }

    public async Task CompleteAsync(Guid jobId, string fileUrl, CancellationToken ct)
    {
        var job = await _db.Set<ExportJob>().FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (job is null) return;
        job.MarkCompleted(fileUrl);
        await _db.SaveChangesAsync(ct);
    }

    public async Task FailAsync(Guid jobId, string reason, CancellationToken ct)
    {
        var job = await _db.Set<ExportJob>().FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (job is null) return;

        job.MarkFailed(reason);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> CancelAsync(Guid jobId, Guid ownerUserId, bool isPrivileged, CancellationToken ct)
    {
        var job = await _db.Set<ExportJob>().FirstOrDefaultAsync(j => j.Id == jobId, ct);
        if (job is null) return false;
        if (!isPrivileged && job.OwnerUserId != ownerUserId) return false;

        try
        {
            job.Cancel();
        }
        catch (DomainException)
        {
            return false;
        }

        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ExportJob?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await _db.Set<ExportJob>().AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, ct);
    }

}

public sealed class ExportJobExecutionService : IExportJobExecutionService
{
    private readonly IExportJobWorkStore _store;
    private readonly IReportRepository _reports;
    private readonly ILogger<ExportJobExecutionService> _logger;

    public ExportJobExecutionService(IExportJobWorkStore store, IReportRepository reports, ILogger<ExportJobExecutionService> logger)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _reports = reports ?? throw new ArgumentNullException(nameof(reports));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<int> ProcessPendingAsync(int batchSize, CancellationToken ct)
    {
        var claimed = await _store.ClaimPendingAsync(batchSize, ct);
        foreach (var job in claimed)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await ProcessOneAsync(job, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Export job {JobId} failed.", job.Id);
                await _store.FailAsync(job.Id, ex.Message, ct);
            }
        }

        return claimed.Count;
    }

    private async Task ProcessOneAsync(ExportJobWorkItem job, CancellationToken ct)
    {
        var reportCode = (job.ReportType ?? string.Empty).Trim().ToLowerInvariant();
        var (payload, extension) = await BuildArtifactAsync(job, reportCode, ct);

        var folder = Path.Combine(AppContext.BaseDirectory, "storage", "exports");
        Directory.CreateDirectory(folder);
        var fileName = $"{SanitizeFileName(reportCode)}-{job.Id:N}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await File.WriteAllTextAsync(fullPath, payload, ct);
        await _store.CompleteAsync(job.Id, fullPath, ct);
    }

    private async Task<(string Payload, string Extension)> BuildArtifactAsync(ExportJobWorkItem job, string reportCode, CancellationToken ct)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var defaultFrom = now.AddDays(-30);

        object data = reportCode switch
        {
            "receipts-issues" => await _reports.GetReceiptsIssuesReportAsync(defaultFrom, now, null, null, ct),
            "factory1-production" => await _reports.GetFactory1ProductionReportAsync(defaultFrom, now, null, ct),
            "nesba-recovered" => await _reports.GetNesbaReportAsync(defaultFrom, now, null, ct),
            "work-unit" => await _reports.GetWorkUnitReportAsync(null, ct),
            "party-activity" => await _reports.GetPartyActivityReportAsync(
                null,
                DateTime.SpecifyKind(defaultFrom.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
                DateTime.SpecifyKind(now.ToDateTime(TimeOnly.MaxValue), DateTimeKind.Utc),
                ct),
            "executive-kpis" => await _reports.GetExecutiveKPIsAsync(defaultFrom, now, ct),
            _ => throw new InvalidOperationException($"Unknown export report code '{job.ReportType}'.")
        };

        var envelope = new
        {
            jobId = job.Id,
            ownerUserId = job.OwnerUserId,
            reportType = reportCode,
            generatedAtUtc = DateTime.UtcNow,
            data
        };

        return (JsonSerializer.Serialize(envelope, options), ".json");
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string((name ?? "report").Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "report" : cleaned;
    }
}

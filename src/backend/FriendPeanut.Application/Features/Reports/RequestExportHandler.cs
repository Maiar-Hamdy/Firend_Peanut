using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Reports;

public record RequestExportCommand(Guid RequestingUserId, string ReportType);
public record ExportJobDto(Guid Id, string Status, string? FileUrl);

public interface IExportJobRepository
{
    Task AddAsync(ExportJob job, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class RequestExportHandler
{
    private readonly IExportJobRepository _repo;

    public RequestExportHandler(IExportJobRepository repo) { _repo = repo; }

    public async Task<ExportJobDto> HandleAsync(RequestExportCommand cmd, CancellationToken ct)
    {
        var job = new ExportJob(Guid.NewGuid(), cmd.RequestingUserId, cmd.ReportType);
        await _repo.AddAsync(job, ct);
        await _repo.SaveChangesAsync(ct);

        // Note: Actual async generation is triggered via a background worker (Emad's S9 broker).
        return new ExportJobDto(job.Id, job.Status, null);
    }
}

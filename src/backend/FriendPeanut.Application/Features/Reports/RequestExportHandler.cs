using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Reports;

public record RequestExportCommand(Guid UserId, string ReportType, string FiltersJson);

public record ExportJobDto(Guid Id, string Status, string? FileUrl);

public interface IExportJobRepository
{
    Task AddAsync(ExportJob job, CancellationToken ct);
    Task<ExportJob?> GetByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class RequestExportHandler
{
    private readonly IExportJobRepository _repo;

    public RequestExportHandler(IExportJobRepository repo)
    {
        _repo = repo;
    }

    public async Task<ExportJobDto> HandleAsync(RequestExportCommand cmd, CancellationToken ct)
    {
        if (cmd.UserId == Guid.Empty)
            throw new DomainException("Unauthorized: User ID is required.");

        // REP-07: Create job with secure identity. FileUrl will be set by background worker.
        var job = new ExportJob(Guid.NewGuid(), cmd.UserId, cmd.ReportType);
        
        await _repo.AddAsync(job, ct);
        await _repo.SaveChangesAsync(ct);

        return new ExportJobDto(job.Id, job.Status, job.FileUrl);
    }
}

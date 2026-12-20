using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Features.Reports;

public sealed record ExportJobWorkItem(Guid Id, Guid OwnerUserId, string ReportType);

public interface IExportJobWorkStore
{
    Task<IReadOnlyList<ExportJobWorkItem>> ClaimPendingAsync(int batchSize, CancellationToken ct);
    Task CompleteAsync(Guid jobId, string fileUrl, CancellationToken ct);
    Task FailAsync(Guid jobId, string reason, CancellationToken ct);
    Task<bool> CancelAsync(Guid jobId, Guid ownerUserId, bool isPrivileged, CancellationToken ct);
    Task<ExportJob?> GetByIdAsync(Guid id, CancellationToken ct);
}

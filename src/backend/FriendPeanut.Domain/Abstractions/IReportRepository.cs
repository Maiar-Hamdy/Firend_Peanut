using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Domain.Abstractions;

public interface IReportRepository
{
    Task<IReadOnlyList<Factory1ProductionRecord>> GetFactory1ProductionReportAsync(
        DateOnly fromDate, DateOnly toDate, Guid? factoryId, CancellationToken ct = default);

    Task<IReadOnlyList<ReceiptsIssuesRecord>> GetReceiptsIssuesReportAsync(
        DateOnly fromDate, DateOnly toDate, Guid? itemId, Guid? warehouseId, CancellationToken ct = default);

    Task<IReadOnlyList<WorkUnitRecord>> GetWorkUnitReportAsync(
        Guid? seasonId, CancellationToken ct = default);
}

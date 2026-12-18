using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Features.Reports.ReceiptsIssuesReport;

public class ReceiptsIssuesReportHandler
{
    private readonly IReportRepository _reportRepo;

    public ReceiptsIssuesReportHandler(IReportRepository reportRepo) => _reportRepo = reportRepo;

    public async Task<Result<IReadOnlyList<ReceiptsIssuesRecord>>> HandleAsync(
        ReceiptsIssuesReportQuery query, CancellationToken ct)
    {
        var records = await _reportRepo.GetReceiptsIssuesReportAsync(
            query.FromDate, query.ToDate, query.ItemId, query.WarehouseId, ct);
        return Result<IReadOnlyList<ReceiptsIssuesRecord>>.Success(records);
    }
}



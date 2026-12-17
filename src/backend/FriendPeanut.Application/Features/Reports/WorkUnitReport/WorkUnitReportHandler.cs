using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Features.Reports.WorkUnitReport;

public class WorkUnitReportHandler
{
    private readonly IReportRepository _reportRepo;

    public WorkUnitReportHandler(IReportRepository reportRepo) => _reportRepo = reportRepo;

    public async Task<Result<IReadOnlyList<WorkUnitRecord>>> HandleAsync(
        WorkUnitReportQuery query, CancellationToken ct)
    {
        var records = await _reportRepo.GetWorkUnitReportAsync(query.SeasonId, ct);
        return Result<IReadOnlyList<WorkUnitRecord>>.Success(records);
    }
}



using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;

namespace FriendPeanut.Application.Features.Reports.Factory1ProductionReport;

/// <summary>
/// Report Handler using IReportRepository (Clean Architecture compliant).
/// Maps Domain Records to Application DTOs.
/// </summary>
public class Factory1ProductionReportHandler
{
    private readonly IReportRepository _reportRepo;

    public Factory1ProductionReportHandler(IReportRepository reportRepo)
    {
        _reportRepo = reportRepo;
    }

    public async Task<Result<IReadOnlyList<Factory1ProductionReportDto>>> HandleAsync(
        Factory1ProductionReportQuery query, 
        CancellationToken ct)
    {
        // Get Domain Records from repository
        var records = await _reportRepo.GetFactory1ProductionReportAsync(
            query.FromDate, 
            query.ToDate, 
            query.FactoryId,
            ct);

        // Map Domain Records -> Application DTOs
        var dtos = records.Select(r => new Factory1ProductionReportDto(
            r.ProductionDate,
            r.OrderNo,
            r.RawMaterialName,
            r.InputQuantity,
            r.FinalProductName,
            r.OutputQuantity,
            r.LossQuantity,
            r.EfficiencyPercentage
        )).ToList();

        return Result<IReadOnlyList<Factory1ProductionReportDto>>.Success(dtos.AsReadOnly());
    }
}



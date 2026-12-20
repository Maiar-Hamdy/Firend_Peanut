using FriendPeanut.Domain.Common;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Agriculture;

namespace FriendPeanut.Application.Features.Reports.ExecutiveOperational;

public record ExecutiveOperationalReportQuery(DateOnly FromDate, DateOnly ToDate);

public class ExecutiveOperationalReportDto
{
    public int TotalPostedProductionOrders { get; set; }
    public decimal TotalStockMovements { get; set; }
    public int ActiveAgriculturalSeasons { get; set; }
    public decimal TotalApprovedCosts { get; set; }
}

public class ExecutiveOperationalReportHandler : IQueryHandler<ExecutiveOperationalReportQuery, Result<ExecutiveOperationalReportDto>>
{
    private readonly IRepository<ProductionOrder> _orderRepo;
    private readonly IRepository<StockDocument> _stockDocRepo;
    private readonly IRepository<AgriculturalSeason> _seasonRepo;
    private readonly IRepository<AgriculturalCost> _costRepo;

    public ExecutiveOperationalReportHandler(
        IRepository<ProductionOrder> orderRepo,
        IRepository<StockDocument> stockDocRepo,
        IRepository<AgriculturalSeason> seasonRepo,
        IRepository<AgriculturalCost> costRepo)
    {
        _orderRepo = orderRepo;
        _stockDocRepo = stockDocRepo;
        _seasonRepo = seasonRepo;
        _costRepo = costRepo;
    }

    public async Task<Result<ExecutiveOperationalReportDto>> HandleAsync(ExecutiveOperationalReportQuery query, CancellationToken cancellationToken)
    {
        var orders = await _orderRepo.GetAllAsync(cancellationToken);
        var stockDocs = await _stockDocRepo.GetAllAsync(cancellationToken);
        var seasons = await _seasonRepo.GetAllAsync(cancellationToken);
        var costs = await _costRepo.GetAllAsync(cancellationToken);

        var productionCount = orders
            .Count(x => x.Status == DocumentStatus.Posted && 
                       x.OrderDate >= query.FromDate && x.OrderDate <= query.ToDate);

        var stockMovements = stockDocs
            .Where(x => x.DocumentDate >= query.FromDate && x.DocumentDate <= query.ToDate && x.Status == DocumentStatus.Posted)
            .Sum(x => x.Lines?.Sum(l => l.Quantity) ?? 0);

        var activeSeasons = seasons
            .Count(x => x.Status == SeasonStatus.Active);

        var totalCosts = costs
            .Where(x => x.CostDate >= query.FromDate && x.CostDate <= query.ToDate && x.IsApproved)
            .Sum(x => x.Amount);

        var result = new ExecutiveOperationalReportDto
        {
            TotalPostedProductionOrders = productionCount,
            TotalStockMovements = stockMovements,
            ActiveAgriculturalSeasons = activeSeasons,
            TotalApprovedCosts = totalCosts
        };

        return Result<ExecutiveOperationalReportDto>.Success(result);
    }
}



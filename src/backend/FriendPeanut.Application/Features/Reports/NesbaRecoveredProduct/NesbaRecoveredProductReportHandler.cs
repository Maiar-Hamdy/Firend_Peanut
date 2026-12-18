using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Reports.NesbaRecoveredProduct;

public record NesbaRecoveredProductReportQuery(DateOnly FromDate, DateOnly ToDate, Guid? FactoryId);

public class NesbaRecoveredProductReportDto
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public decimal TotalInputQuantity { get; set; }
    public decimal TotalOutputQuantity { get; set; }
    public decimal RecoveryPercentage { get; set; }
}

public class NesbaRecoveredProductReportHandler : IQueryHandler<NesbaRecoveredProductReportQuery, Result<List<NesbaRecoveredProductReportDto>>>
{
    private readonly IRepository<ProductionOrder> _orderRepo;

    public NesbaRecoveredProductReportHandler(IRepository<ProductionOrder> orderRepo)
    {
        _orderRepo = orderRepo;
    }

    public async Task<Result<List<NesbaRecoveredProductReportDto>>> HandleAsync(NesbaRecoveredProductReportQuery query, CancellationToken cancellationToken)
    {
        var allOrders = await _orderRepo.GetAllAsync(cancellationToken);
        
        // Fixed: Use actual enum and properties
        var filteredOrders = allOrders
            .Where(x => x.OrderDate >= query.FromDate && x.OrderDate <= query.ToDate && 
                       (query.FactoryId == null || x.FactoryId == query.FactoryId) &&
                       x.Status == DocumentStatus.Posted)
            .Take(100)
            .ToList();

        var data = filteredOrders.Select(x => new NesbaRecoveredProductReportDto
        {
            OrderId = x.Id,
            OrderNumber = x.OrderNumber,
            TotalInputQuantity = (x.Inputs != null ? (x.Inputs?.Sum(i => i.Quantity) ?? 0m) : 0m),
            TotalOutputQuantity = (x.Outputs != null ? (x.Outputs?.Sum(o => o.Quantity) ?? 0m) : 0m),
            RecoveryPercentage = ((x.Inputs != null ? (x.Inputs?.Sum(i => i.Quantity) ?? 0m) : 0m)) > 0 
                ? (((x.Outputs != null ? (x.Outputs?.Sum(o => o.Quantity) ?? 0m) : 0m)) / (x.Inputs?.Sum(i => i.Quantity) ?? 0m)) * 100 
                : 0
        }).ToList();

        return Result<List<NesbaRecoveredProductReportDto>>.Success(data);
    }
}








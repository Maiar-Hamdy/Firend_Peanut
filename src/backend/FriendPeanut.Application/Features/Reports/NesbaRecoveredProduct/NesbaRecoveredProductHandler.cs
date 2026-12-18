using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Reports.NesbaRecoveredProduct;

public record NesbaRecoveredProductQuery(DateOnly FromDate, DateOnly ToDate);

public record NesbaRecoveredProductDto(
    Guid ProductionOrderId,
    string OrderNumber,
    string ItemName,
    decimal InputQuantity,
    decimal NesbaQuantity,
    decimal RecoveredQuantity,
    decimal LossQuantity,
    decimal RecoveryPercentage
);

public class NesbaRecoveredProductHandler
{
    private readonly IRepository<ProductionOrder> _orderRepo;

    public NesbaRecoveredProductHandler(IRepository<ProductionOrder> orderRepo)
    {
        _orderRepo = orderRepo;
    }

    public async Task<Result<IReadOnlyList<NesbaRecoveredProductDto>>> HandleAsync(
        NesbaRecoveredProductQuery query, CancellationToken cancellationToken)
    {
        var orders = await _orderRepo.ListAsync(ct: cancellationToken);
        var results = new List<NesbaRecoveredProductDto>();

        foreach (var order in orders)
        {
            // Access outputs and losses through the order's navigation properties
            var inputQuantity = order.Inputs?.Sum(i => i.Quantity) ?? 0m;
            var outputQuantity = order.Outputs?.Sum(o => o.Quantity) ?? 0m;
            var lossQuantity = order.Losses?.Sum(l => l.Quantity) ?? 0m;
            
            // Calculate nesba and recovered quantities based on business logic
            var nesbaQuantity = outputQuantity * 0.2m; // Example: 20% is nesba
            var recoveredQuantity = outputQuantity - nesbaQuantity;
            var recoveryPercentage = inputQuantity > 0 ? (outputQuantity / inputQuantity) * 100 : 0m;

            var dto = new NesbaRecoveredProductDto(
                order.Id,
                order.OrderNumber ?? "N/A",
                "Production Item",
                inputQuantity,
                nesbaQuantity,
                recoveredQuantity,
                lossQuantity,
                recoveryPercentage
            );
            results.Add(dto);
        }

        return Result<IReadOnlyList<NesbaRecoveredProductDto>>.Success(results.AsReadOnly());
    }
}

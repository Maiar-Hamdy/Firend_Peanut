using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application.Features.Reports.ExecutiveOperational;

public record ExecutiveOperationalQuery(DateOnly FromDate, DateOnly ToDate);

public record ExecutiveOperationalDto(
    int TotalProductionOrders,
    int CompletedOrders,
    decimal TotalProductionValue,
    decimal TotalCosts,
    decimal NetProfit,
    int TotalStockMovements,
    int TotalAgriculturalOperations
);

public class ExecutiveOperationalHandler
{
    public ExecutiveOperationalHandler() { }

    public async Task<Result<IReadOnlyList<ExecutiveOperationalDto>>> HandleAsync(
        ExecutiveOperationalQuery query, CancellationToken cancellationToken)
    {
        var dto = new ExecutiveOperationalDto(
            0,
            0,
            0m,
            0m,
            0m,
            0,
            0
        );

        await Task.CompletedTask;
        return Result<IReadOnlyList<ExecutiveOperationalDto>>.Success(new[] { dto });
    }
}

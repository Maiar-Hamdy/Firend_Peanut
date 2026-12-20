using System;

namespace FriendPeanut.Application.Features.Manufacturing.RecordSortingCost;

public record RecordSortingCostCommand(Guid ProductionOrderId, decimal CostAmount, string Description);

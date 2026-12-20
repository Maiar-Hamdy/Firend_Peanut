using System;

namespace FriendPeanut.Application.Features.Manufacturing.Peeling;

public record ExecutePeelingOrderCommand(
    Guid ProductionOrderId,
    Guid InputItemId,
    Guid OutputItemId,
    Guid WarehouseId,
    decimal InputQuantity,
    decimal OutputQuantity,
    decimal ShellLossQuantity,
    Guid? LotId = null,
    decimal LaborCost = 0m,
    string Currency = "EGP",
    string? RunCode = null);

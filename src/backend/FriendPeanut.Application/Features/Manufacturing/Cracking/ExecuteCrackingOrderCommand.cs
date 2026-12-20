using System;

namespace FriendPeanut.Application.Features.Manufacturing.Cracking;

public record ExecuteCrackingOrderCommand(
    Guid ProductionOrderId,
    Guid InputItemId,
    Guid KernelOutputItemId,
    Guid WarehouseId,
    decimal InputQuantity,
    decimal KernelOutputQuantity,
    decimal WasteLossQuantity,
    Guid? LotId = null,
    decimal EnergyCost = 0m,
    string Currency = "EGP",
    string? RunCode = null);

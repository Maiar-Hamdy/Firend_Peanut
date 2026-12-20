using System;

namespace FriendPeanut.Application.Features.Manufacturing.ExternalProduction;

public record ExecuteExternalProductionCommand(
    Guid ProductionOrderId,
    Guid InputItemId,
    Guid OutputItemId,
    Guid WarehouseId,
    decimal InputQuantity,
    decimal OutputQuantity,
    decimal LossQuantity,
    decimal VendorServiceFee,
    string VendorName,
    Guid? LotId = null,
    string Currency = "EGP",
    string? RunCode = null);

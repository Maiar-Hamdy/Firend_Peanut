using System;

namespace FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;

public record ReceiveHarvestCommand(
    Guid SeasonId,
    Guid WorkUnitId,
    DateOnly HarvestDate,
    decimal QuantityBase,
    Guid LotId,
    Guid ItemId,
    Guid WarehouseId,
    Guid ReceivedBy
);

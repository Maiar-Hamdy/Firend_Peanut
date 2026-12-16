using System;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;

public record ReceiveHarvestCommand(
    Guid AgriStageId,
    Guid ItemId,
    Guid LotId,
    decimal QuantityBase,
    Guid WarehouseId,
    Guid CreatedBy
);

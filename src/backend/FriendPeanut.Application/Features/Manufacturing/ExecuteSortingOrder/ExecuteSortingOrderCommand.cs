using System;
using System.Collections.Generic;

namespace FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;

public record ExecuteSortingOrderCommand(
    Guid SortingOrderId,
    List<SortingInputLine> Inputs,
    List<SortingOutputLine> Outputs,
    List<SortingLossLine> Losses,
    Guid ExecutedBy,
    Guid WarehouseId
);

public record SortingInputLine(Guid ItemId, Guid LotId, decimal QuantityBase);
public record SortingOutputLine(Guid ItemId, Guid LotId, decimal QuantityBase, string OutputKind);
public record SortingLossLine(Guid ItemId, Guid LotId, decimal QuantityBase, string Reason);

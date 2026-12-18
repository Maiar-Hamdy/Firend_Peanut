using System;
using System.Collections.Generic;

namespace FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;

public record ReconcileSortingOrderCommand(
    Guid SortingOrderId,
    IReadOnlyList<ReconcileLine> Lines,
    Guid ReconciledBy
);

public record ReconcileLine(
    Guid InputItemId,
    Guid InputLotId,
    decimal InputQuantity,
    IReadOnlyList<OutputItem> Outputs,
    decimal LossQuantity,
    string? LossReason
);

public record OutputItem(
    Guid ItemId,
    Guid LotId,
    decimal QuantityBase,
    string OutputKind // FINAL, INTERMEDIATE, BYPRODUCT, RECOVERED
);

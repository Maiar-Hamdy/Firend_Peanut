using System;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalStock;

public record GetAgriculturalStockQuery(Guid? SeasonId, int Page, int PageSize);

public record AgriculturalStockDto(
    Guid ItemId,
    Guid WarehouseId,
    Guid? LotId,
    decimal OnHandQuantity,
    string UnitCode,
    decimal ReservedQuantity,
    decimal AvailableQuantity
);

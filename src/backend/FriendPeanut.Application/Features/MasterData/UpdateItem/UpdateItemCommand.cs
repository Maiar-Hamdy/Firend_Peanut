using System;

namespace FriendPeanut.Application.Features.MasterData.UpdateItem;

public record UpdateItemCommand(
    Guid ItemId,
    string Code,
    string NameAr,
    Guid CategoryId,
    Guid BaseUnitId,
    decimal BaseConversionFactor,
    bool IsStocked,
    Guid UpdatedBy
);

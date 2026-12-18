using System;

namespace FriendPeanut.Application.Features.MasterData.CreateItem;

public record CreateItemCommand(
    string Code,
    string NameAr,
    Guid CategoryId,
    Guid BaseUnitId,
    decimal BaseConversionFactor,
    bool IsStocked
);

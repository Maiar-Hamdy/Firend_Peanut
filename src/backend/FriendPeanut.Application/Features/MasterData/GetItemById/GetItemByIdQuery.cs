using System;

namespace FriendPeanut.Application.Features.MasterData.GetItemById;

public record GetItemByIdQuery(Guid ItemId);
public record ItemDto(
    Guid Id,
    string Code,
    string NameAr,
    Guid CategoryId,
    Guid BaseUnitId,
    bool IsActive,
    DateTime CreatedAt
);

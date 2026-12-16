using System;

namespace FriendPeanut.Application.Features.Manufacturing.CreateSortingOrder;

public record CreateSortingOrderCommand(
    Guid FactoryId,
    Guid ResponsibleUserId,
    DateOnly DocumentDate,
    Guid CreatedBy
);

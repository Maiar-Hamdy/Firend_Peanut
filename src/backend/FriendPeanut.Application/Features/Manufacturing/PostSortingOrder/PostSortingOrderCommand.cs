using System;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;

public record PostSortingOrderCommand(Guid SortingOrderId, Guid PostedBy);

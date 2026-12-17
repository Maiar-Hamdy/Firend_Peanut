using System;

namespace FriendPeanut.Application.Features.MasterData.DeactivateItem;

public record DeactivateItemCommand(Guid ItemId, Guid DeactivatedBy, string Reason);

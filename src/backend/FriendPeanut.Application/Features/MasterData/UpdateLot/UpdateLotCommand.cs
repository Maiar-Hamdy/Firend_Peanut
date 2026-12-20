using System;

namespace FriendPeanut.Application.Features.MasterData.UpdateLot;

public record UpdateLotCommand(Guid Id, string LotNumber, string Description);

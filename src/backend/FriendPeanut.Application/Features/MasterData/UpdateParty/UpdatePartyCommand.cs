using System;

namespace FriendPeanut.Application.Features.MasterData.UpdateParty;

public record UpdatePartyCommand(Guid Id, string? Phone);

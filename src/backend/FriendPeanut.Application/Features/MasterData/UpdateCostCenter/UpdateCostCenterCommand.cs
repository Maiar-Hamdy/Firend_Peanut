using System;

namespace FriendPeanut.Application.Features.MasterData.UpdateCostCenter;

public record UpdateCostCenterCommand(Guid Id, string NameAr, string NameEn);

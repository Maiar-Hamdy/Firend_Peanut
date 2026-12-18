using System;

namespace FriendPeanut.Application.Features.Agriculture.ManageWorkUnits;

public record ManageWorkUnitsCommand(
    Guid Id,
    Guid SeasonId,
    string Code,
    string NameAr,
    decimal AreaFeddan,
    string Action
);

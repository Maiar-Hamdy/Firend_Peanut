using System;

namespace FriendPeanut.Application.Features.Agriculture.ManageAgriculturalStages;

public record ManageAgriculturalStagesCommand(
    Guid Id,
    Guid WorkUnitId,
    string NameAr,
    int SequenceNo,
    DateOnly? StartsOn,
    DateOnly? EndsOn
);

using System;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application.Features.Agriculture.ManageSeasons;

public record ManageSeasonsCommand(
    Guid Id,
    string Code,
    string NameAr,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    string Action // "Create", "Update", "Activate", "Close"
);

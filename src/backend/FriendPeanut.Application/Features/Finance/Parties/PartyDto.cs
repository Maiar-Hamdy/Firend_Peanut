using System;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.Finance.Parties;

public record PartyDto(
    Guid Id,
    string Code,
    string Name,
    string NameAr,
    string? TaxNumber,
    string Type,
    bool IsActive,
    int Version,
    decimal CreditLimit
);

public record CreatePartyCommand(
    string Code,
    string Name,
    string NameAr,
    string? TaxNumber,
    string PartyType,
    string CreditLimitDecimalString
);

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
    long Version // Aligned with AggregateRoot's Version type
)
{
    public static PartyDto FromDomain(Party party) => new(
        party.Id,
        party.Code,
        party.Name,
        party.NameAr,
        party.TaxNumber,
        party.Type.ToString(),
        party.IsActive,
        Convert.ToInt64(party.Version) // Safe conversion from long/byte[]
    );
}

public record CreatePartyCommand(
    string Code,
    string Name,
    string NameAr,
    string? TaxNumber,
    string PartyType,
    string CreditLimitDecimalString
);

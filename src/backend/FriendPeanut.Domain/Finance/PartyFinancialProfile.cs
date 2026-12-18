using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance;

/// <summary>
/// Extension entity to hold financial-specific data for a Party.
/// Solves the issue where Yara's MasterData.Party lacks CreditLimit and has private setters for TaxNumber.
/// </summary>
public class PartyFinancialProfile : AggregateRoot
{
    public Guid PartyId { get; private set; }
    public string? TaxNumber { get; private set; }
    public decimal CreditLimit { get; private set; }
    public bool IsFinanciallyActive { get; private set; }

    private PartyFinancialProfile() { }

    public PartyFinancialProfile(Guid id, Guid partyId, string? taxNumber, decimal creditLimit) : base(id)
    {
        if (creditLimit < 0) throw new DomainException("Credit limit cannot be negative.");
        PartyId = partyId;
        TaxNumber = taxNumber?.Trim();
        CreditLimit = creditLimit;
        IsFinanciallyActive = true;
    }

    public void UpdateCreditLimit(decimal newLimit)
    {
        if (newLimit < 0) throw new DomainException("Credit limit cannot be negative.");
        CreditLimit = newLimit;
    }
}

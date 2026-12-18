using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Finance;

public class PartyBalance : AggregateRoot
{
    public Guid PartyId { get; private set; }
    public decimal Balance { get; private set; }
    public string Currency { get; private set; } = null!;
    public DateTime AsOfDate { get; private set; }
    public virtual Party Party { get; private set; } = null!;

    private PartyBalance() { }
    public PartyBalance(Guid id, Guid partyId, decimal balance, string currency, DateTime asOfDate) : base(id)
    {
        PartyId = partyId; Balance = balance; Currency = currency; AsOfDate = asOfDate;
    }
}

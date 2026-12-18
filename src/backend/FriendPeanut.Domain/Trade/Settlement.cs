using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Trade;

public class Settlement : AggregateRoot
{
    public Guid TradeDocumentId { get; private set; }
    public Guid CashDocumentId { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public DateTime SettledAtUtc { get; private set; }

    private Settlement() { }

    public Settlement(Guid id, Guid tradeDocumentId, Guid cashDocumentId, decimal allocatedAmount) : base(id)
    {
        if (allocatedAmount <= 0) throw new DomainException("Settlement amount must be positive.");
        TradeDocumentId = tradeDocumentId;
        CashDocumentId = cashDocumentId;
        AllocatedAmount = allocatedAmount;
        SettledAtUtc = DateTime.UtcNow;
    }
}

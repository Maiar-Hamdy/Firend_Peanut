using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Trade;

public class QuantityDiscrepancyReview : AggregateRoot
{
    public Guid TradeDocumentId { get; private set; }
    public decimal RequestedQty { get; private set; }
    public decimal ActualQty { get; private set; }
    public string Reason { get; private set; } = null!;
    public string Status { get; private set; } = null!;

    private QuantityDiscrepancyReview() { }
    public QuantityDiscrepancyReview(Guid id, Guid tradeDocumentId, decimal requestedQty, decimal actualQty, string reason, string status) : base(id)
    {
        TradeDocumentId = tradeDocumentId; RequestedQty = requestedQty; ActualQty = actualQty; Reason = reason; Status = status;
    }
}

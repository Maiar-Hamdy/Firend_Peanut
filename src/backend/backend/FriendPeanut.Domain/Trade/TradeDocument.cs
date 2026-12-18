using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Trade;

public class TradeDocument : AggregateRoot
{
    public string Type { get; private set; } = null!; // "Sale", "Purchase"
    public Guid PartyId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal RemainingBalance { get; private set; }
    public string Currency { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public DateTime DateUtc { get; private set; }
    public DateTime? DueDate { get; private set; }

    private TradeDocument() { }
    public TradeDocument(Guid id, string type, Guid partyId, Guid warehouseId, decimal totalAmount, decimal remainingBalance, string currency, string status, DateTime dateUtc, DateTime? dueDate) : base(id)
    {
        Type = type; PartyId = partyId; WarehouseId = warehouseId; TotalAmount = totalAmount;
        RemainingBalance = remainingBalance; Currency = currency; Status = status; DateUtc = dateUtc; DueDate = dueDate;
    }
}

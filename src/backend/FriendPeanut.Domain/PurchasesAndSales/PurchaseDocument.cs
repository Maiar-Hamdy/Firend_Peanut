using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.PurchasesAndSales;

public class PurchaseDocument : AggregateRoot
{
    public string DocumentNumber { get; set; } = string.Empty;
    public Guid PartyId { get; set; }
    public DateOnly DocumentDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
}

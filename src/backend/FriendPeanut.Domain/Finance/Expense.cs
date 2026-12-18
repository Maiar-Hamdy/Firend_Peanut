using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance;

public class Expense : AggregateRoot
{
    public string ReferenceNumber { get; private set; } = null!;
    public Guid CostCenterId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTime ExpenseDateUtc { get; private set; }
    public string Description { get; private set; } = null!;
    public Guid? AgriculturalPayoutId { get; private set; } // FIN-06: Prevents double recognition

    private Expense() { }

    public Expense(Guid id, string referenceNumber, Guid costCenterId, decimal amount, DateTime expenseDateUtc, string description, Guid? agriculturalPayoutId = null) : base(id)
    {
        if (amount <= 0) throw new DomainException("Expense amount must be positive.");
        
        ReferenceNumber = referenceNumber;
        CostCenterId = costCenterId;
        Amount = amount;
        ExpenseDateUtc = expenseDateUtc;
        Description = description;
        AgriculturalPayoutId = agriculturalPayoutId;
    }
}

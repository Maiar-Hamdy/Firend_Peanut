using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FriendPeanut.Domain.Trade;

public enum TradeDocumentType { SalesInvoice, PurchaseInvoice, SalesReturn, PurchaseReturn }
public enum TradeDocumentStatus { Draft, Submitted, Approved, Posted, Cancelled }

public class TradeDocument : AggregateRoot
{
    public string DocumentNumber { get; private set; } = null!;
    public TradeDocumentType Type { get; private set; }
    public TradeDocumentStatus Status { get; private set; }
    public Guid PartyId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public DateTime DocumentDateUtc { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public Guid? OriginalDocumentId { get; private set; } // For returns
    public List<TradeDocumentLine> Lines { get; private set; } = new();

    private TradeDocument() { }

    public TradeDocument(
        Guid id, string documentNumber, TradeDocumentType type,
        Guid partyId, Guid warehouseId, string currencyCode,
        DateTime documentDateUtc, Guid? originalDocumentId = null) : base(id)
    {
        DocumentNumber = Guard.AgainstNullOrWhiteSpace(documentNumber, nameof(documentNumber));
        Type = type;
        PartyId = partyId;
        WarehouseId = warehouseId;
        CurrencyCode = Guard.AgainstNullOrWhiteSpace(currencyCode, nameof(currencyCode));
        DocumentDateUtc = documentDateUtc;
        OriginalDocumentId = originalDocumentId;
        Status = TradeDocumentStatus.Draft;
        TotalAmount = 0m;
        AllocatedAmount = 0m;
    }

    public void AddLine(Guid itemId, decimal quantity, decimal unitPrice)
    {
        if (Status != TradeDocumentStatus.Draft) throw new DomainException("Can only add lines to draft documents.");
        if (quantity <= 0) throw new DomainException("Quantity must be positive.");
        if (unitPrice < 0) throw new DomainException("Unit price cannot be negative.");

        var lineTotal = quantity * unitPrice;
        Lines.Add(new TradeDocumentLine(Guid.NewGuid(), Id, itemId, quantity, unitPrice, lineTotal, false, null));
        TotalAmount += lineTotal;
    }

    public void AddReturnLine(Guid originalDocumentId, Guid itemId, decimal quantity, decimal unitPrice, Guid originalLineId)
    {
        if (Status != TradeDocumentStatus.Draft) throw new DomainException("Can only add return lines to draft documents.");
        if (quantity <= 0) throw new DomainException("Return quantity must be positive.");
        if (unitPrice < 0) throw new DomainException("Unit price cannot be negative.");

        OriginalDocumentId = originalDocumentId;
        var lineTotal = quantity * unitPrice;
        Lines.Add(new TradeDocumentLine(Guid.NewGuid(), Id, itemId, quantity, unitPrice, lineTotal, true, originalLineId));
        TotalAmount += lineTotal;
    }

    public void Submit()
    {
        if (Status != TradeDocumentStatus.Draft) throw new DomainException("Only draft documents can be submitted.");
        if (Lines.Count == 0) throw new DomainException("Cannot submit a document with no lines.");
        Status = TradeDocumentStatus.Submitted;
    }

    public void Approve()
    {
        if (Status != TradeDocumentStatus.Submitted) throw new DomainException("Only submitted documents can be approved.");
        Status = TradeDocumentStatus.Approved;
    }

    public void Post()
    {
        if (Status != TradeDocumentStatus.Approved) throw new DomainException("Only approved documents can be posted.");
        Status = TradeDocumentStatus.Posted;
    }

    public decimal GetRemainingBalance() => TotalAmount - AllocatedAmount;

    public void ApplyAllocation(decimal amount)
    {
        if (amount <= 0) throw new DomainException("Allocation amount must be positive.");
        if (amount > GetRemainingBalance()) throw new DomainException($"Cannot allocate {amount}. Remaining balance is {GetRemainingBalance()}.");
        AllocatedAmount += amount;
    }
}

public class TradeDocumentLine : Entity
{
    public Guid TradeDocumentId { get; private set; }
    public Guid ItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }
    public bool IsReturnLine { get; private set; }
    public Guid? OriginalLineItemId { get; private set; }

    private TradeDocumentLine() { }

    public TradeDocumentLine(Guid id, Guid tradeDocumentId, Guid itemId, decimal quantity, decimal unitPrice, decimal lineTotal, bool isReturnLine, Guid? originalLineItemId) : base(id)
    {
        TradeDocumentId = tradeDocumentId;
        ItemId = itemId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineTotal = lineTotal;
        IsReturnLine = isReturnLine;
        OriginalLineItemId = originalLineItemId;
    }
}

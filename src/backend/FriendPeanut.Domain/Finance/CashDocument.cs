using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance;

public enum CashDocumentType { Receipt, Payment, Transfer }
public enum CashDocumentStatus { Draft, Approved, Posted, Cancelled }

public class CashDocument : AggregateRoot
{
    public string DocumentNumber { get; private set; } = null!;
    public CashDocumentType Type { get; private set; }
    public CashDocumentStatus Status { get; private set; }
    public Guid CashAccountId { get; private set; }
    public Guid? CounterpartyAccountId { get; private set; }
    public Guid? PartyId { get; private set; } // FIN-04: Attribution
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public DateTime TransactionDateUtc { get; private set; }
    public Guid AccountingPeriodId { get; private set; }
    public string Description { get; private set; } = null!;
    public string? IdempotencyKey { get; private set; }

    private CashDocument() { }

    public CashDocument(
        Guid id, string documentNumber, CashDocumentType type,
        Guid cashAccountId, Guid? partyId, Guid? counterpartyAccountId,
        decimal amount, string currencyCode, DateTime transactionDateUtc,
        Guid accountingPeriodId, string description, string? idempotencyKey = null) : base(id)
    {
        DocumentNumber = Guard.AgainstNullOrWhiteSpace(documentNumber, nameof(documentNumber));
        Type = type;
        CashAccountId = cashAccountId;
        PartyId = partyId;
        CounterpartyAccountId = counterpartyAccountId;
        if (amount <= 0) throw new DomainException("Amount must be positive.");
        Amount = amount;
        CurrencyCode = Guard.AgainstNullOrWhiteSpace(currencyCode, nameof(currencyCode));
        TransactionDateUtc = transactionDateUtc;
        AccountingPeriodId = accountingPeriodId;
        Description = Guard.AgainstNullOrWhiteSpace(description, nameof(description));
        IdempotencyKey = idempotencyKey;
        Status = CashDocumentStatus.Draft;
    }

    public void Approve()
    {
        if (Status != CashDocumentStatus.Draft) throw new DomainException("Only draft documents can be approved.");
        Status = CashDocumentStatus.Approved;
    }

    public void Post()
    {
        if (Status != CashDocumentStatus.Approved) throw new DomainException("Only approved documents can be posted.");
        Status = CashDocumentStatus.Posted;
        // TODO: Trigger balance effect here in P1
    }

    public void Cancel()
    {
        if (Status == CashDocumentStatus.Posted) throw new DomainException("Posted documents cannot be cancelled. Create a reversal.");
        Status = CashDocumentStatus.Cancelled;
    }
}

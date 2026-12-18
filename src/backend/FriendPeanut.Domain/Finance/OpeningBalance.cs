using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance;

public enum OpeningBalanceStatus
{
    Staged,
    Reviewed,
    Approved,
    Posted
}

public class OpeningBalance : AggregateRoot
{
    public Guid BatchId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal DebitBalance { get; private set; }
    public decimal CreditBalance { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public OpeningBalanceStatus Status { get; private set; }
    public string? SourceEvidenceReference { get; private set; }

    private OpeningBalance() { }

    public OpeningBalance(
        Guid id,
        Guid batchId,
        Guid accountId,
        decimal debitBalance,
        decimal creditBalance,
        string currencyCode,
        string? sourceEvidenceReference) : base(id)
    {
        if (debitBalance < 0 || creditBalance < 0) throw new DomainException("Balances cannot be negative.");
        if (debitBalance > 0 && creditBalance > 0) throw new DomainException("An account cannot have both debit and credit opening balance.");
        BatchId = batchId;
        AccountId = accountId;
        DebitBalance = debitBalance;
        CreditBalance = creditBalance;
        CurrencyCode = Guard.AgainstNullOrWhiteSpace(currencyCode, nameof(currencyCode));
        SourceEvidenceReference = sourceEvidenceReference;
        Status = OpeningBalanceStatus.Staged;
    }

    public void Review() => Status = OpeningBalanceStatus.Reviewed;
    public void Approve()
    {
        if (Status != OpeningBalanceStatus.Reviewed) throw new DomainException("Only reviewed balances can be approved.");
        Status = OpeningBalanceStatus.Approved;
    }
    public void Post()
    {
        if (Status != OpeningBalanceStatus.Approved) throw new DomainException("Only approved balances can be posted.");
        Status = OpeningBalanceStatus.Posted;
    }
}

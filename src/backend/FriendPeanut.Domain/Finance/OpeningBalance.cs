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
    public Guid AccountingPeriodId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal DebitBalance { get; private set; }
    public decimal CreditBalance { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public OpeningBalanceStatus Status { get; private set; }
    public string? EvidenceReference { get; private set; }
    public string? ReviewedBy { get; private set; }
    public string? ApprovedBy { get; private set; }

    private OpeningBalance() { }

    public OpeningBalance(
        Guid id,
        Guid accountingPeriodId,
        Guid accountId,
        decimal debitBalance,
        decimal creditBalance,
        string currencyCode,
        string? evidenceReference) : base(id)
    {
        if (debitBalance < 0 || creditBalance < 0)
            throw new DomainException("Debit and credit balances must be non-negative.");
        if (debitBalance > 0 && creditBalance > 0)
            throw new DomainException("An opening balance cannot have both debit and credit.");
        if (debitBalance == 0 && creditBalance == 0)
            throw new DomainException("An opening balance must have either debit or credit.");

        AccountingPeriodId = accountingPeriodId;
        AccountId = accountId;
        DebitBalance = debitBalance;
        CreditBalance = creditBalance;
        CurrencyCode = currencyCode;
        EvidenceReference = evidenceReference;
        Status = OpeningBalanceStatus.Staged;
    }

    public void Review(string reviewedBy)
    {
        if (Status != OpeningBalanceStatus.Staged)
            throw new DomainException("Only staged opening balances can be reviewed.");
        Status = OpeningBalanceStatus.Reviewed;
        ReviewedBy = reviewedBy;
    }

    public void Approve(string approvedBy)
    {
        if (Status != OpeningBalanceStatus.Reviewed)
            throw new DomainException("Only reviewed opening balances can be approved.");
        Status = OpeningBalanceStatus.Approved;
        ApprovedBy = approvedBy;
    }

    public void Post()
    {
        if (Status != OpeningBalanceStatus.Approved)
            throw new DomainException("Only approved opening balances can be posted.");
        Status = OpeningBalanceStatus.Posted;
    }
}

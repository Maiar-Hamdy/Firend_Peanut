using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Finance;

public class FinancialDocument : Document
{
    public string FinancialType { get; private set; } = null!;
    public Guid CashBankAccountId { get; private set; }
    public Guid? CounterAccountId { get; private set; }
    public Guid? PartyId { get; private set; }
    public Money Amount { get; private set; } = null!;
    public Guid? JournalDocumentId { get; private set; }

    private FinancialDocument() { }

    public FinancialDocument(
        Guid id, string documentNo, DateOnly documentDate, Guid createdBy,
        string financialType, Guid cashBankAccountId, Money amount)
        : base(id, documentNo, "FINANCIAL", documentDate, createdBy)
    {
        FinancialType = financialType == "RECEIPT" || financialType == "PAYMENT" || financialType == "TRANSFER"
            ? financialType
            : throw new Common.Exceptions.DomainException("Financial type must be RECEIPT, PAYMENT, or TRANSFER.");
        CashBankAccountId = cashBankAccountId;
        Amount = amount ?? throw new Common.Exceptions.DomainException("Amount is required.");
    }

    public void SetTransferCounterAccount(Guid counterAccountId)
    {
        if (FinancialType != "TRANSFER")
            throw new Common.Exceptions.BusinessRuleViolationException("Only TRANSFER documents can have a counter account.");
        if (counterAccountId == CashBankAccountId)
            throw new Common.Exceptions.BusinessRuleViolationException("Counter account must be different from cash/bank account.");
        CounterAccountId = counterAccountId;
    }

    public void LinkJournal(Guid journalDocumentId)
    {
        JournalDocumentId = journalDocumentId;
    }
}

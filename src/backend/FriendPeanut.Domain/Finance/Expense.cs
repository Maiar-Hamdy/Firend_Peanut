using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Finance;

public class Expense : Document
{
    public Guid CostCenterId { get; private set; }
    public Guid? PartyId { get; private set; }
    public Money Amount { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public Guid? FinancialDocumentId { get; private set; }
    public Guid? JournalDocumentId { get; private set; }

    private Expense() { }

    public Expense(
        Guid id, string documentNo, DateOnly documentDate, Guid createdBy,
        Guid costCenterId, Money amount, string description)
        : base(id, documentNo, "EXPENSE", documentDate, createdBy)
    {
        CostCenterId = costCenterId;
        Amount = amount ?? throw new Common.Exceptions.DomainException("Amount is required.");
        Description = Guard.AgainstNullOrWhiteSpace(description, nameof(description));
    }

    public void LinkFinancialDocument(Guid financialDocumentId)
    {
        FinancialDocumentId = financialDocumentId;
    }

    public void LinkJournal(Guid journalDocumentId)
    {
        JournalDocumentId = journalDocumentId;
    }
}

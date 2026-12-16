using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Finance;

public class JournalEntry : Document
{
    public Guid? SourceDocumentId { get; private set; }
    public string Description { get; private set; } = null!;

    private readonly List<JournalLine> _lines = new();
    public IReadOnlyCollection<JournalLine> Lines => _lines.AsReadOnly();

    private JournalEntry() { }

    public JournalEntry(Guid id, string documentNo, DateOnly documentDate, Guid createdBy, string description)
        : base(id, documentNo, "JOURNAL", documentDate, createdBy)
    {
        Description = Guard.AgainstNullOrWhiteSpace(description, nameof(description));
    }

    public void AddLine(JournalLine line)
    {
        if (Status != DocumentStatus.Draft)
            throw new BusinessRuleViolationException("Cannot add lines to non-Draft journal.");
        _lines.Add(line);
    }

    public void ValidateBalance()
    {
        decimal totalDebit = _lines.Sum(l => l.Debit);
        decimal totalCredit = _lines.Sum(l => l.Credit);
        if (totalDebit != totalCredit)
            throw new BusinessRuleViolationException("Journal entry must be balanced (Debit == Credit).");
    }
}

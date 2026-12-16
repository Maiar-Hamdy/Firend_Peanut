using FriendPeanut.Domain.Common;
namespace FriendPeanut.Domain.Finance;
public class JournalLine : Entity {
    public Guid JournalEntryId { get; private set; }
    public int LineNo { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid? CostCenterId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    private JournalLine() { }
    public JournalLine(Guid id, Guid journalId, int lineNo, Guid accountId, decimal debit, decimal credit) : base(id) {
        JournalEntryId = journalId; LineNo = lineNo; AccountId = accountId;
        if ((debit > 0 && credit > 0) || (debit == 0 && credit == 0)) 
            throw new Common.Exceptions.DomainException("A journal line must be either Debit OR Credit, not both or neither.");
        Debit = debit; Credit = credit;
    }
}

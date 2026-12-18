using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FriendPeanut.Domain.Finance;

public enum JournalStatus
{
    Draft,
    Submitted,
    Approved,
    Posted,
    Reversed
}

public class JournalEntry : AggregateRoot
{
    public string ReferenceNumber { get; private set; } = null!;
    public DateTime TransactionDateUtc { get; private set; }
    public Guid AccountingPeriodId { get; private set; }
    public string Description { get; private set; } = null!;
    public JournalStatus Status { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public Guid? ReversesJournalId { get; private set; }
    public List<JournalLine> Lines { get; private set; } = new();

    private JournalEntry() { }

    public JournalEntry(
        Guid id,
        string referenceNumber,
        DateTime transactionDateUtc,
        Guid accountingPeriodId,
        string description,
        string? idempotencyKey = null) : base(id)
    {
        ReferenceNumber = Guard.AgainstNullOrWhiteSpace(referenceNumber, nameof(referenceNumber));
        TransactionDateUtc = transactionDateUtc;
        AccountingPeriodId = accountingPeriodId;
        Description = Guard.AgainstNullOrWhiteSpace(description, nameof(description));
        IdempotencyKey = idempotencyKey;
        Status = JournalStatus.Draft;
    }

    public void AddLine(Guid accountId, decimal debit, decimal credit, string? narration = null)
    {
        if (debit < 0 || credit < 0) throw new DomainException("Debit and credit must be non-negative.");
        if (debit > 0 && credit > 0) throw new DomainException("A line cannot have both debit and credit.");
        if (debit == 0 && credit == 0) throw new DomainException("A line must have either debit or credit.");

        Lines.Add(new JournalLine(Guid.NewGuid(), Id, accountId, debit, credit, narration));
    }

    public void ValidateBalanced()
    {
        if (Lines.Count == 0) throw new DomainException("Journal must have at least one line.");
        var totalDebit = Lines.Sum(l => l.Debit);
        var totalCredit = Lines.Sum(l => l.Credit);
        if (totalDebit != totalCredit)
            throw new DomainException($"Journal is unbalanced. Total debit: {totalDebit}, Total credit: {totalCredit}.");
    }

    public void Submit()
    {
        if (Status != JournalStatus.Draft) throw new DomainException("Only draft journals can be submitted.");
        ValidateBalanced();
        Status = JournalStatus.Submitted;
    }

    public void Approve()
    {
        if (Status != JournalStatus.Submitted) throw new DomainException("Only submitted journals can be approved.");
        Status = JournalStatus.Approved;
    }

    public void Post()
    {
        if (Status != JournalStatus.Approved) throw new DomainException("Only approved journals can be posted.");
        Status = JournalStatus.Posted;
    }

    public void Reverse(Guid reversedByJournalId)
    {
        if (Status != JournalStatus.Posted) throw new DomainException("Only posted journals can be reversed.");
        if (ReversesJournalId != null) throw new DomainException("This journal has already been reversed.");
        
        Status = JournalStatus.Reversed;
        ReversesJournalId = reversedByJournalId;
    }
}

public class JournalLine : AggregateRoot
{
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    public string? Narration { get; private set; }

    private JournalLine() { }

    public JournalLine(Guid id, Guid journalEntryId, Guid accountId, decimal debit, decimal credit, string? narration) : base(id)
    {
        JournalEntryId = journalEntryId;
        AccountId = accountId;
        Debit = debit;
        Credit = credit;
        Narration = narration;
    }
}

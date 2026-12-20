using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Journals;

public interface IJournalLifecycleRepository
{
    Task<JournalEntry?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(JournalEntry journal, CancellationToken ct);
    Task AddBalanceEffectAsync(BalanceEffect effect, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class ApproveJournalHandler
{
    private readonly IJournalLifecycleRepository _repo;
    public ApproveJournalHandler(IJournalLifecycleRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var journal = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Journal not found.");
        journal.Approve();
        await _repo.SaveChangesAsync(ct);
    }
}

public class PostJournalHandler
{
    private readonly IJournalLifecycleRepository _repo;
    public PostJournalHandler(IJournalLifecycleRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var journal = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Journal not found.");

        if (journal.Status != JournalStatus.Approved)
            throw new DomainException("Only approved journals can be posted.");

        if (!journal.Lines.Any())
            throw new DomainException("Cannot post a journal with no lines.");

        var totalDebit = journal.Lines.Sum(l => l.Debit);
        var totalCredit = journal.Lines.Sum(l => l.Credit);
        if (totalDebit != totalCredit || totalDebit <= 0)
            throw new DomainException("Journal must be balanced with positive totals before posting.");

        journal.Post();

        // FIN-07: Create balance effects for each line
        foreach (var line in journal.Lines)
        {
            if (line.Debit > 0)
            {
                var debitEffect = new BalanceEffect(
                    Guid.NewGuid(), journal.Id, "Journal", line.AccountId, line.Debit, "Debit", journal.TransactionDateUtc);
                await _repo.AddBalanceEffectAsync(debitEffect, ct);
            }
            if (line.Credit > 0)
            {
                var creditEffect = new BalanceEffect(
                    Guid.NewGuid(), journal.Id, "Journal", line.AccountId, line.Credit, "Credit", journal.TransactionDateUtc);
                await _repo.AddBalanceEffectAsync(creditEffect, ct);
            }
        }

        await _repo.SaveChangesAsync(ct);
    }
}

public class ReverseJournalHandler
{
    private readonly IJournalLifecycleRepository _repo;
    public ReverseJournalHandler(IJournalLifecycleRepository repo) { _repo = repo; }

    public async Task<JournalDto> HandleAsync(Guid idToReverse, CancellationToken ct)
    {
        var original = await _repo.GetByIdAsync(idToReverse, ct) ?? throw new DomainException("Journal not found.");

        if (original.Status != JournalStatus.Posted)
            throw new DomainException("Only posted journals can be reversed.");

        var reversal = new JournalEntry(
            Guid.NewGuid(),
            $"REV-{original.ReferenceNumber}",
            DateTime.UtcNow,
            original.AccountingPeriodId,
            $"Reversal of {original.ReferenceNumber}",
            null);

        foreach (var line in original.Lines)
        {
            reversal.AddLine(line.AccountId, line.Credit, line.Debit, $"Reversal of {line.Narration}");
        }

        reversal.Submit();
        reversal.Approve();
        reversal.Post();

        // Post offsetting BalanceEffects so ledger balances actually reverse
        foreach (var line in reversal.Lines)
        {
            if (line.Debit > 0)
            {
                await _repo.AddBalanceEffectAsync(
                    new BalanceEffect(Guid.NewGuid(), reversal.Id, "Journal", line.AccountId, line.Debit, "Debit", reversal.TransactionDateUtc),
                    ct);
            }
            if (line.Credit > 0)
            {
                await _repo.AddBalanceEffectAsync(
                    new BalanceEffect(Guid.NewGuid(), reversal.Id, "Journal", line.AccountId, line.Credit, "Credit", reversal.TransactionDateUtc),
                    ct);
            }
        }

        original.Reverse(reversal.Id);

        await _repo.AddAsync(reversal, ct);
        await _repo.SaveChangesAsync(ct);

        return new JournalDto(
            reversal.Id,
            reversal.ReferenceNumber,
            reversal.Status.ToString(),
            reversal.Lines.Sum(l => l.Debit),
            reversal.Lines.Sum(l => l.Credit));
    }
}

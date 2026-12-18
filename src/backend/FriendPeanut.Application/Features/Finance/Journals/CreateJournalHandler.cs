using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Journals;

public record JournalLineDto(Guid AccountId, decimal Debit, decimal Credit, string? Narration);

public record CreateJournalCommand(
    string ReferenceNumber,
    DateTime TransactionDateUtc,
    Guid AccountingPeriodId,
    string Description,
    string? IdempotencyKey,
    List<JournalLineDto> Lines
);

public record JournalDto(
    Guid Id,
    string ReferenceNumber,
    string Status,
    decimal TotalDebit,
    decimal TotalCredit
);

public interface IJournalRepository
{
    Task<JournalEntry?> FindByIdempotencyKeyAsync(string key, CancellationToken ct);
    Task<AccountingPeriod?> GetPeriodAsync(Guid id, CancellationToken ct);
    Task<Account?> GetAccountAsync(Guid id, CancellationToken ct);
    Task AddAsync(JournalEntry journal, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class CreateJournalHandler
{
    private readonly IJournalRepository _repository;

    public CreateJournalHandler(IJournalRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<JournalDto> HandleAsync(CreateJournalCommand command, CancellationToken ct)
    {
        // Idempotency check (FIN-04/07 overlap)
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existing = await _repository.FindByIdempotencyKeyAsync(command.IdempotencyKey, ct);
            if (existing != null)
                return MapToDto(existing);
        }

        // Period validation (FIN-02)
        var period = await _repository.GetPeriodAsync(command.AccountingPeriodId, ct)
            ?? throw new DomainException("Accounting period not found.");
        period.EnsureOpenForMutation(command.TransactionDateUtc);

        var journal = new JournalEntry(
            Guid.NewGuid(),
            command.ReferenceNumber,
            command.TransactionDateUtc,
            command.AccountingPeriodId,
            command.Description,
            command.IdempotencyKey
        );

        foreach (var line in command.Lines)
        {
            var account = await _repository.GetAccountAsync(line.AccountId, ct)
                ?? throw new DomainException($"Account {line.AccountId} not found.");
            account.EnsurePostingAllowed();
            journal.AddLine(line.AccountId, line.Debit, line.Credit, line.Narration);
        }

        journal.ValidateBalanced();
        journal.Submit();

        await _repository.AddAsync(journal, ct);
        await _repository.SaveChangesAsync(ct);

        return MapToDto(journal);
    }

    private static JournalDto MapToDto(JournalEntry j) => new(
        j.Id, j.ReferenceNumber, j.Status.ToString(),
        System.Linq.Enumerable.Sum(j.Lines, l => l.Debit),
        System.Linq.Enumerable.Sum(j.Lines, l => l.Credit)
    );
}

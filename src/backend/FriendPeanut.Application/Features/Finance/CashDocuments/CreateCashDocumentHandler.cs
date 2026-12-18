using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.CashDocuments;

public record CreateCashDocumentCommand(
    string DocumentNumber,
    string Type,
    Guid CashAccountId,
    decimal Amount,
    string CurrencyCode,
    DateTime TransactionDateUtc,
    Guid AccountingPeriodId,
    string Description,
    string? IdempotencyKey
);

public record CashDocumentDto(Guid Id, string DocumentNumber, string Type, decimal Amount, string Status);

public interface ICashDocumentRepository
{
    Task<CashDocument?> FindByIdempotencyKeyAsync(string key, CancellationToken ct);
    Task<AccountingPeriod?> GetPeriodAsync(Guid id, CancellationToken ct);
    Task<Account?> GetAccountAsync(Guid id, CancellationToken ct);
    Task AddAsync(CashDocument doc, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class CreateCashDocumentHandler
{
    private readonly ICashDocumentRepository _repository;

    public CreateCashDocumentHandler(ICashDocumentRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<CashDocumentDto> HandleAsync(CreateCashDocumentCommand command, CancellationToken ct)
    {
        // Idempotency (FIN-04: Duplicate/retried payments do not change balance twice)
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existing = await _repository.FindByIdempotencyKeyAsync(command.IdempotencyKey, ct);
            if (existing != null)
                return new CashDocumentDto(existing.Id, existing.DocumentNumber, existing.Type.ToString(), existing.Amount, existing.Status.ToString());
        }

        if (!Enum.TryParse<CashDocumentType>(command.Type, true, out var docType))
            throw new DomainException("Invalid document type.");

        var period = await _repository.GetPeriodAsync(command.AccountingPeriodId, ct)
            ?? throw new DomainException("Accounting period not found.");
        period.EnsureOpenForMutation(command.TransactionDateUtc);

        var cashAccount = await _repository.GetAccountAsync(command.CashAccountId, ct)
            ?? throw new DomainException("Cash account not found.");
        cashAccount.EnsurePostingAllowed();

        var doc = new CashDocument(
            Guid.NewGuid(),
            command.DocumentNumber,
            docType,
            command.CashAccountId,
            command.Amount,
            command.CurrencyCode,
            command.TransactionDateUtc,
            command.AccountingPeriodId,
            command.Description,
            command.IdempotencyKey
        );

        await _repository.AddAsync(doc, ct);
        await _repository.SaveChangesAsync(ct);

        return new CashDocumentDto(doc.Id, doc.DocumentNumber, doc.Type.ToString(), doc.Amount, doc.Status.ToString());
    }
}

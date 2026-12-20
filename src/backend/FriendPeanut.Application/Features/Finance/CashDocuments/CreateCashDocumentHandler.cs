using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.CashDocuments;

public record CreateCashDocumentCommand(
    string DocumentNumber, string Type, Guid CashAccountId, Guid? PartyId, Guid? CounterpartyAccountId,
    decimal Amount, string CurrencyCode, DateTime TransactionDateUtc, Guid AccountingPeriodId, string Description, string? IdempotencyKey
);

public record CashDocumentDto(Guid Id, string DocumentNumber, string Type, decimal Amount, string Status, Guid? PartyId);

public class CreateCashDocumentHandler
{
    private readonly ICashDocumentRepository _repository;
    public CreateCashDocumentHandler(ICashDocumentRepository repository) { _repository = repository; }

    public async Task<CashDocumentDto> HandleAsync(CreateCashDocumentCommand command, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
        {
            var existing = await _repository.FindByIdempotencyKeyAsync(command.IdempotencyKey, ct);
            if (existing != null)
                return new CashDocumentDto(existing.Id, existing.DocumentNumber, existing.Type.ToString(), existing.Amount, existing.Status.ToString(), existing.PartyId);
        }

        if (!Enum.TryParse<CashDocumentType>(command.Type, true, out var docType))
            throw new DomainException("Invalid document type.");

        var period = await _repository.GetPeriodAsync(command.AccountingPeriodId, ct) ?? throw new DomainException("Accounting period not found.");
        period.EnsureOpenForMutation(command.TransactionDateUtc);

        var cashAccount = await _repository.GetAccountAsync(command.CashAccountId, ct) ?? throw new DomainException("Cash account not found.");
        cashAccount.EnsurePostingAllowed();

        var doc = new CashDocument(
            Guid.NewGuid(), command.DocumentNumber, docType, command.CashAccountId,
            command.PartyId, command.CounterpartyAccountId, command.Amount, command.CurrencyCode,
            command.TransactionDateUtc, command.AccountingPeriodId, command.Description, command.IdempotencyKey
        );

        await _repository.AddAsync(doc, ct);
        await _repository.SaveChangesAsync(ct);

        return new CashDocumentDto(doc.Id, doc.DocumentNumber, doc.Type.ToString(), doc.Amount, doc.Status.ToString(), doc.PartyId);
    }
}

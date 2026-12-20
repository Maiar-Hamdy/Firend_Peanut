using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.CashDocuments;

public class ApproveCashDocumentHandler
{
    private readonly ICashDocumentRepository _repo;
    public ApproveCashDocumentHandler(ICashDocumentRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Cash document not found.");

        // FIN-04: Validate currency matches account
        var account = await _repo.GetAccountAsync(doc.CashAccountId, ct);
        if (account != null && !string.Equals(account.CurrencyCode, doc.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new DomainException($"Document currency {doc.CurrencyCode} does not match account currency {account.CurrencyCode}.");

        doc.Approve();
        await _repo.SaveChangesAsync(ct);
    }
}

public class PostCashDocumentHandler
{
    private readonly ICashDocumentRepository _repo;
    public PostCashDocumentHandler(ICashDocumentRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Cash document not found.");

        if (doc.Status != CashDocumentStatus.Approved)
            throw new DomainException("Only approved documents can be posted.");

        // FIN-04: Re-verify cash account currency on post
        var cashAccount = await _repo.GetAccountAsync(doc.CashAccountId, ct);
        if (cashAccount != null && !string.Equals(cashAccount.CurrencyCode, doc.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new DomainException($"Document currency {doc.CurrencyCode} does not match account currency {cashAccount.CurrencyCode}.");

        doc.Post();

        // Primary leg on cash/bank account
        var cashEffectType = doc.Type == CashDocumentType.Receipt ? "Debit" : "Credit";
        var cashEffect = new BalanceEffect(
            Guid.NewGuid(),
            doc.Id,
            "CashDocument",
            doc.CashAccountId,
            doc.Amount,
            cashEffectType,
            doc.TransactionDateUtc);
        await _repo.AddBalanceEffectAsync(cashEffect, ct);

        // Offsetting double-entry leg when counterparty account is specified
        if (doc.CounterpartyAccountId.HasValue && doc.CounterpartyAccountId.Value != Guid.Empty)
        {
            var offsetEffectType = doc.Type == CashDocumentType.Receipt ? "Credit" : "Debit";
            var offsetEffect = new BalanceEffect(
                Guid.NewGuid(),
                doc.Id,
                "CashDocument",
                doc.CounterpartyAccountId.Value,
                doc.Amount,
                offsetEffectType,
                doc.TransactionDateUtc);
            await _repo.AddBalanceEffectAsync(offsetEffect, ct);
        }

        await _repo.SaveChangesAsync(ct);
    }
}

public class CancelCashDocumentHandler
{
    private readonly ICashDocumentRepository _repo;
    public CancelCashDocumentHandler(ICashDocumentRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Cash document not found.");
        doc.Cancel();
        await _repo.SaveChangesAsync(ct);
    }
}

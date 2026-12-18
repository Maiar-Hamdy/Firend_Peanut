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
        if (account != null && account.CurrencyCode != doc.CurrencyCode)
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
        
        doc.Post();
        
        // Create balance effect (simplified - actual ledger integration deferred to Yara)
        var effect = new BalanceEffect(
            Guid.NewGuid(),
            doc.Id,
            "CashDocument",
            doc.CashAccountId,
            doc.Amount,
            doc.Type == CashDocumentType.Receipt ? "Debit" : "Credit",
            doc.TransactionDateUtc
        );
        
        await _repo.AddBalanceEffectAsync(effect, ct);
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

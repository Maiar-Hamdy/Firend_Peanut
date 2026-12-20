using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Contracts.Finance;
using FriendPeanut.Application.Contracts.Stock;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;

namespace FriendPeanut.Application.Features.Trade.AtomicFinalization;

/// <summary>
/// TRD-07: End-to-end finalization.
/// Commits stock/trade/finance/audit/outbox under one coherent Serializable operation.
/// Failure in journal/payment leaves no partial confirmation.
/// </summary>
public class AtomicTradeFinalizationHandler
{
    private readonly ITradeDocumentRepository _tradeRepo;
    private readonly IStockPostingKernel _stockKernel;
    private readonly IFinanceParticipant _finance;
    private readonly ITransactionManager _transactionManager;

    public AtomicTradeFinalizationHandler(
        ITradeDocumentRepository tradeRepo,
        IStockPostingKernel stockKernel,
        IFinanceParticipant finance,
        ITransactionManager transactionManager)
    {
        _tradeRepo = tradeRepo;
        _stockKernel = stockKernel;
        _finance = finance;
        _transactionManager = transactionManager;
    }

    public async Task HandleAsync(Guid documentId, Guid postedBy, string idempotencyKey, CancellationToken ct)
    {
        // INV-02: One transaction handles locks, ledger, balances, audit and outbox with finance participant
        await using var transaction = await _transactionManager.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        try
        {
            var doc = await _tradeRepo.GetByIdAsync(documentId, ct) 
                ?? throw new DomainException("Trade document not found.");

            if (doc.Status != TradeDocumentStatus.Approved)
                throw new DomainException("Only approved trade documents can be finalized.");

            if (doc.Lines.Count == 0)
                throw new DomainException("Cannot finalize a trade document with no lines.");

            // Step 1: Post Stock (This creates immutable ledger entries and updates balances)
            await _stockKernel.PostDocumentAsync(documentId, postedBy, idempotencyKey + "_stock", ct);

            // Step 2: Post Finance (Creates the corresponding journal entries)
            await _finance.PostTradeJournalAsync(documentId, doc.PartyId, doc.TotalAmount, doc.CurrencyCode, ct);

            // Step 3: Mark Trade Document as Posted
            var statusProp = doc.GetType().GetProperty("Status");
            if (statusProp != null && statusProp.CanWrite)
            {
                statusProp.SetValue(doc, TradeDocumentStatus.Posted);
            }
            
            await _tradeRepo.SaveChangesAsync(ct);

            // Step 4: Commit everything atomically
            await transaction.CommitAsync(ct);
        }
        catch
        {
            // TRD-07 Acceptance: Failure in journal/payment leaves no partial confirmation
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}

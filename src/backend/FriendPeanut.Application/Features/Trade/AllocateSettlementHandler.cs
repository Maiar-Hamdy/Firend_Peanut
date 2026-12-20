using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

public record AllocateSettlementCommand(Guid TradeDocumentId, Guid CashDocumentId, decimal Amount);

public interface ISettlementRepository
{
    Task AddAsync(Settlement settlement, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface ICashDocumentSettlementRepository
{
    Task<CashDocument?> GetCashDocumentByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class AllocateSettlementHandler
{
    private readonly ITradeDocumentRepository _tradeRepo;
    private readonly ISettlementRepository _settlementRepo;
    private readonly ICashDocumentSettlementRepository _cashRepo;

    public AllocateSettlementHandler(ITradeDocumentRepository tradeRepo, ISettlementRepository settlementRepo, ICashDocumentSettlementRepository cashRepo)
    {
        _tradeRepo = tradeRepo;
        _settlementRepo = settlementRepo;
        _cashRepo = cashRepo;
    }

    public async Task HandleAsync(AllocateSettlementCommand cmd, CancellationToken ct)
    {
        if (cmd.Amount <= 0)
            throw new DomainException("Settlement amount must be positive.");

        var tradeDoc = await _tradeRepo.GetByIdAsync(cmd.TradeDocumentId, ct)
            ?? throw new DomainException("Trade document not found.");

        if (tradeDoc.Status != TradeDocumentStatus.Posted)
            throw new DomainException("Can only settle posted trade documents.");

        // FIN-08: Ensure cash document is posted
        var cashDoc = await _cashRepo.GetCashDocumentByIdAsync(cmd.CashDocumentId, ct)
            ?? throw new DomainException("Cash document not found.");

        if (cashDoc.Status != CashDocumentStatus.Posted)
            throw new DomainException("Can only allocate posted cash documents.");

        // FIN-08 / TRD-06: Enforce matching currencies
        if (!string.Equals(tradeDoc.CurrencyCode, cashDoc.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new DomainException($"Currency mismatch: trade document is {tradeDoc.CurrencyCode} while cash document is {cashDoc.CurrencyCode}.");

        // FIN-08 / TRD-06: Guard against allocating more than the cash document total
        if (cmd.Amount > cashDoc.Amount)
            throw new DomainException($"Cannot allocate {cmd.Amount}. Cash document amount is {cashDoc.Amount}.");

        // Enforce trade document remaining balance (throws DomainException if over-allocated)
        tradeDoc.ApplyAllocation(cmd.Amount);

        var settlement = new Settlement(Guid.NewGuid(), cmd.TradeDocumentId, cmd.CashDocumentId, cmd.Amount);

        await _settlementRepo.AddAsync(settlement, ct);

        // FIN-08: Concurrency control - SaveChanges will throw DbUpdateConcurrencyException if Version mismatches
        await _tradeRepo.SaveChangesAsync(ct);
    }
}

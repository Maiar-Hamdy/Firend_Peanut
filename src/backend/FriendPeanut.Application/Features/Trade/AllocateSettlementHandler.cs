using FriendPeanut.Domain.Trade;
using FriendPeanut.Domain.Shared;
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

public class AllocateSettlementHandler
{
    private readonly ITradeDocumentRepository _tradeRepo;
    private readonly ISettlementRepository _settlementRepo;

    public AllocateSettlementHandler(ITradeDocumentRepository tradeRepo, ISettlementRepository settlementRepo)
    {
        _tradeRepo = tradeRepo;
        _settlementRepo = settlementRepo;
    }

    public async Task HandleAsync(AllocateSettlementCommand cmd, CancellationToken ct)
    {
        // FIN-08 / TRD-06: Load trade document with concurrency in mind
        var tradeDoc = await _tradeRepo.GetByIdAsync(cmd.TradeDocumentId, ct)
            ?? throw new DomainException("Trade document not found.");

        if (tradeDoc.Status != TradeDocumentStatus.Posted)
            throw new DomainException("Can only settle posted documents.");

        // This enforces the open-item allocation limit
        tradeDoc.ApplyAllocation(cmd.Amount);

        var settlement = new Settlement(Guid.NewGuid(), cmd.TradeDocumentId, cmd.CashDocumentId, cmd.Amount);
        
        await _settlementRepo.AddAsync(settlement, ct);
        await _tradeRepo.SaveChangesAsync(ct); // Saves both trade doc update and settlement
    }
}

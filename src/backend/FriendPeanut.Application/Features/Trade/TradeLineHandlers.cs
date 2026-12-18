using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

public record AddTradeLineCommand(Guid TradeDocumentId, Guid ItemId, decimal Quantity, decimal UnitPrice);

public class AddTradeLineHandler
{
    private readonly ITradeDocumentRepository _repo;
    public AddTradeLineHandler(ITradeDocumentRepository repo) { _repo = repo; }

    public async Task HandleAsync(AddTradeLineCommand cmd, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(cmd.TradeDocumentId, ct) 
            ?? throw new DomainException("Trade document not found.");

        if (doc.Status != TradeDocumentStatus.Draft)
            throw new DomainException("Can only add lines to draft trade documents.");

        doc.AddLine(cmd.ItemId, cmd.Quantity, cmd.UnitPrice);
        await _repo.SaveChangesAsync(ct);
    }
}

public record ApproveTradeDocumentCommand(Guid TradeDocumentId);

public interface IStockRequestPort
{
    Task CreateStockRequestAsync(Guid tradeDocumentId, CancellationToken ct);
}

public class ApproveTradeDocumentHandler
{
    private readonly ITradeDocumentRepository _repo;
    private readonly IStockRequestPort _stockPort;

    public ApproveTradeDocumentHandler(ITradeDocumentRepository repo, IStockRequestPort stockPort)
    {
        _repo = repo;
        _stockPort = stockPort;
    }

    public async Task HandleAsync(ApproveTradeDocumentCommand cmd, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(cmd.TradeDocumentId, ct) 
            ?? throw new DomainException("Trade document not found.");

        if (doc.Status != TradeDocumentStatus.Submitted)
            throw new DomainException("Only submitted documents can be approved.");

        doc.Approve();
        
        // TRD-03: Idempotent stock request creation on approval
        await _stockPort.CreateStockRequestAsync(doc.Id, ct);

        await _repo.SaveChangesAsync(ct);
    }
}

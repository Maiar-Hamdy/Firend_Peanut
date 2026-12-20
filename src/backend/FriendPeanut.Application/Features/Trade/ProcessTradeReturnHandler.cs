using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

public record ProcessTradeReturnCommand(
    Guid OriginalTradeDocumentId, Guid ItemId, decimal ReturnQuantity, decimal ReturnUnitPrice, Guid OriginalLineId
);

public class ProcessTradeReturnHandler
{
    private readonly ITradeDocumentRepository _repo;
    public ProcessTradeReturnHandler(ITradeDocumentRepository repo) { _repo = repo; }

    public async Task HandleAsync(ProcessTradeReturnCommand cmd, CancellationToken ct)
    {
        var originalDoc = await _repo.GetByIdAsync(cmd.OriginalTradeDocumentId, ct) 
            ?? throw new DomainException("Original trade document not found.");

        if (originalDoc.Status != TradeDocumentStatus.Posted)
            throw new DomainException("Can only return posted trade documents.");

        var originalLine = originalDoc.Lines.FirstOrDefault(l => l.Id == cmd.OriginalLineId && !l.IsReturnLine)
            ?? throw new DomainException("Original line not found in document.");

        // TRD-05: Enforce cumulative return cap
        var alreadyReturned = originalDoc.Lines
            .Where(l => l.IsReturnLine && l.OriginalLineItemId == cmd.OriginalLineId)
            .Sum(l => l.Quantity);

        var eligibleToReturn = originalLine.Quantity - alreadyReturned;

        if (cmd.ReturnQuantity > eligibleToReturn)
            throw new DomainException($"Return quantity {cmd.ReturnQuantity} exceeds eligible remaining quantity {eligibleToReturn}.");

        // Create a new return document or add return line. For simplicity, we create a new return document.
        var returnDoc = new TradeDocument(
            Guid.NewGuid(),
            $"RET-{originalDoc.DocumentNumber}-{Guid.NewGuid().ToString().Substring(0, 4)}",
            originalDoc.Type == TradeDocumentType.SalesInvoice ? TradeDocumentType.SalesReturn : TradeDocumentType.PurchaseReturn,
            originalDoc.PartyId,
            originalDoc.WarehouseId,
            originalDoc.CurrencyCode,
            DateTime.UtcNow,
            originalDoc.Id
        );

        returnDoc.AddReturnLine(cmd.OriginalTradeDocumentId, cmd.ItemId, cmd.ReturnQuantity, cmd.ReturnUnitPrice, cmd.OriginalLineId);
        
        returnDoc.Submit();
        returnDoc.Approve();
        returnDoc.Post();

        await _repo.AddAsync(returnDoc, ct);
        await _repo.SaveChangesAsync(ct);
    }
}

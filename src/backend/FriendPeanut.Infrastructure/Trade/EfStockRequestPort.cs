using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Trade;

/// <summary>
/// Real idempotent implementation of IStockRequestPort creating a draft StockDocument
/// (Receipt/Issue) from an approved TradeDocument.
/// </summary>
public sealed class EfStockRequestPort : IStockRequestPort
{
    private readonly FriendPeanutDbContext _db;

    public EfStockRequestPort(FriendPeanutDbContext db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public async Task CreateStockRequestAsync(Guid tradeDocumentId, CancellationToken ct)
    {
        // Idempotency: do not create duplicate stock requests for the same trade document.
        var exists = await _db.StockDocuments.AsNoTracking()
            .AnyAsync(d => d.ReferenceId == tradeDocumentId && d.ReferenceType == "TradeDocument", ct);
        if (exists) return;

        var tradeDoc = await _db.TradeDocuments
            .Include(t => t.Lines)
            .FirstOrDefaultAsync(t => t.Id == tradeDocumentId, ct)
            ?? throw new DomainException($"Trade document {tradeDocumentId} not found.");

        if (tradeDoc.Lines.Count == 0)
            throw new DomainException("Cannot create stock request for a trade document with no lines.");

        var docType = tradeDoc.Type switch
        {
            TradeDocumentType.SalesInvoice => StockDocumentType.Issue,
            TradeDocumentType.PurchaseInvoice => StockDocumentType.Receipt,
            TradeDocumentType.SalesReturn => StockDocumentType.Receipt,
            TradeDocumentType.PurchaseReturn => StockDocumentType.Issue,
            _ => throw new DomainException($"Unsupported trade document type: {tradeDoc.Type}")
        };

        var stockDoc = new StockDocument(
            Guid.NewGuid(),
            docType,
            tradeDoc.Id,
            "TradeDocument",
            tradeDoc.WarehouseId,
            DateOnly.FromDateTime(tradeDoc.DocumentDateUtc));

        foreach (var line in tradeDoc.Lines)
        {
            stockDoc.Lines.Add(new StockDocumentLine(stockDoc.Id, line.ItemId, line.Quantity));
        }

        // No SaveChanges here: the approval handler owns the single commit so the
        // trade approval and its stock request persist atomically (no nested commit).
        _db.StockDocuments.Add(stockDoc);
    }
}

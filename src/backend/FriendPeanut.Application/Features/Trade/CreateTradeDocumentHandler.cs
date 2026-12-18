using FriendPeanut.Domain.Trade;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

public record CreateTradeDocumentCommand(
    string DocumentNumber, string Type, Guid PartyId, Guid WarehouseId,
    string CurrencyCode, DateTime DocumentDateUtc
);

public record TradeDocumentDto(Guid Id, string DocumentNumber, string Status, decimal TotalAmount, decimal RemainingBalance);

public interface ITradeDocumentRepository
{
    Task<TradeDocument?> GetByNumberAsync(string number, CancellationToken ct);
    Task<TradeDocument?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(TradeDocument doc, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public class CreateTradeDocumentHandler
{
    private readonly ITradeDocumentRepository _repo;

    public CreateTradeDocumentHandler(ITradeDocumentRepository repo) { _repo = repo; }

    public async Task<TradeDocumentDto> HandleAsync(CreateTradeDocumentCommand cmd, CancellationToken ct)
    {
        var existing = await _repo.GetByNumberAsync(cmd.DocumentNumber.Trim(), ct);
        if (existing != null) throw new DomainException($"Document number '{cmd.DocumentNumber}' already exists.");

        if (!Enum.TryParse<TradeDocumentType>(cmd.Type, true, out var type))
            throw new DomainException("Invalid document type.");

        var doc = new TradeDocument(Guid.NewGuid(), cmd.DocumentNumber.Trim(), type, cmd.PartyId, cmd.WarehouseId, cmd.CurrencyCode, cmd.DocumentDateUtc);
        
        // Note: Lines are typically added via a separate command in a real app. 
        // For Sprint 3 baseline, we create the header.
        await _repo.AddAsync(doc, ct);
        await _repo.SaveChangesAsync(ct);

        return new TradeDocumentDto(doc.Id, doc.DocumentNumber, doc.Status.ToString(), doc.TotalAmount, doc.GetRemainingBalance());
    }
}

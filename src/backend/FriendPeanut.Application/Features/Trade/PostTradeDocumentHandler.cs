using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

public class PostTradeDocumentHandler
{
    private readonly ITradeDocumentRepository _repo;
    public PostTradeDocumentHandler(ITradeDocumentRepository repo) { _repo = repo; }

    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct) ?? throw new DomainException("Trade document not found.");
        doc.Post();
        await _repo.SaveChangesAsync(ct);
    }
}

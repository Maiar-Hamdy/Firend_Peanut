using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Trade;

/// <summary>
/// Port to Yara's stock kernel. Implemented as a stub until Yara's S7 tasks are complete.
/// </summary>
public class StubStockRequestPort : IStockRequestPort
{
    public Task CreateStockRequestAsync(Guid tradeDocumentId, CancellationToken ct)
    {
        // In production, this would call Yara's kernel to create a storekeeper request.
        // For now, it's a no-op stub that satisfies the interface for idempotent testing.
        return Task.CompletedTask;
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;

namespace FriendPeanut.Application.Features.Inventory.PrintStockDocument;

public record PrintResult(string StorageKey, string ContentType, long ByteCount);

public class PrintStockDocumentHandler
{
    public async Task<Result<PrintResult>> HandleAsync(PrintStockDocumentCommand command, CancellationToken ct)
    {
        // Generate print document (PDF/HTML) and return storage reference
        var storageKey = $"prints/{command.DocumentId}.{command.Format.ToLower()}";
        return Result<PrintResult>.Success(new PrintResult(storageKey, $"application/{command.Format.ToLower()}", 0));
    }
}



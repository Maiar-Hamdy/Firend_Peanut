using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.ReverseStockDocument;

public record ReverseStockDocumentCommand(Guid OriginalDocumentId, string ReversedBy, string Reason);

public class ReverseStockDocumentHandler : ICommandHandler<ReverseStockDocumentCommand, Result<bool>>
{
    private readonly IRepository<StockDocument> _repo;
    private readonly IUnitOfWork _unitOfWork;

    public ReverseStockDocumentHandler(IRepository<StockDocument> repo, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(ReverseStockDocumentCommand command, CancellationToken cancellationToken)
    {
        var document = await _repo.GetByIdAsync(command.OriginalDocumentId, cancellationToken);
        if (document == null) return Result<bool>.Failure("Document not found.");

        if (document.Status != DocumentStatus.Posted)
            return Result<bool>.Failure("Only posted documents can be reversed.");

        var reversalDoc = new StockDocument(
            Guid.NewGuid(),
            document.DocumentType == StockDocumentType.Issue ? StockDocumentType.Receipt : StockDocumentType.Issue,
            document.ReferenceId,
            $"Reversal of {document.DocumentNo} by {command.ReversedBy}. Reason: {command.Reason}",
            document.WarehouseId,
            DateOnly.FromDateTime(DateTime.UtcNow)
        );

        await _repo.AddAsync(reversalDoc, cancellationToken);
        
        document.Status = DocumentStatus.Cancelled;
        await _repo.UpdateAsync(document, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

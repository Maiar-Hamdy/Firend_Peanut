using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.ReverseStockDocument;

public class ReverseStockDocumentHandler
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReverseStockDocumentHandler(IDocumentRepository documentRepository, IUnitOfWork unitOfWork)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ReverseStockDocumentCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var originalDoc = await _documentRepository.GetByIdAsync(command.OriginalDocumentId, ct);
            if (originalDoc == null || originalDoc.Status != DocumentStatus.Posted)
                return Result<Guid>.Failure("Only POSTED documents can be reversed.");

            // Business Rule: Create a new reversal document, do not mutate the original
            var reversalId = Guid.NewGuid();
            var reversalDoc = new StockDocument(
                reversalId, 
                $"REV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8]}", 
                DateOnly.FromDateTime(DateTime.UtcNow), 
                command.ReversedBy, 
                "REVERSAL", 
                ((StockDocument)originalDoc).WarehouseId // Simplified cast for example
            );

            // Note: In a full implementation, we would copy lines with inverted Direction
            // and link them via document_reversals table in Infrastructure.
            
            await _documentRepository.AddAsync(reversalDoc, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return Result<Guid>.Success(reversalId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}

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
    private readonly IRepository<StockDocument> _docRepo;
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public ReverseStockDocumentHandler(IRepository<StockDocument> docRepo, IStockBalanceRepository balanceRepo, IUnitOfWork unitOfWork)
    {
        _docRepo = docRepo;
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ReverseStockDocumentCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var doc = await _docRepo.GetByIdAsync(command.OriginalDocumentId, ct);
            if (doc == null) return Result<Guid>.Failure("Document not found.");

            // FIXED: Use DateOnly.FromDateTime
            var reversalDocId = Guid.NewGuid();
            var reversalDoc = new StockDocument(
                reversalDocId, 
                "REV-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"), 
                DateOnly.FromDateTime(DateTime.UtcNow), // FIXED: Convert DateTime to DateOnly
                doc.WarehouseId, 
                $"Reversal of {doc.DocumentNo}: {command.Reason}", 
                command.ReversedBy
            );
            
            await _docRepo.AddAsync(reversalDoc, ct);
            
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<Guid>.Success(reversalDocId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}

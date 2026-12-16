using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Inventory.FinalizeStockCount;

public class FinalizeStockCountHandler
{
    private readonly IUnitOfWork _unitOfWork;

    public FinalizeStockCountHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid?>> HandleAsync(FinalizeStockCountCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            Guid? adjustmentDocId = null;
            if (command.GenerateAdjustmentDocument)
            {
                adjustmentDocId = Guid.NewGuid();
                // Create adjustment document based on count differences
            }
            
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<Guid?>.Success(adjustmentDocId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid?>.Failure(ex.Message);
        }
    }
}

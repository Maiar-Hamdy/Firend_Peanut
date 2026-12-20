using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;

public class ReconcileSortingOrderHandler
{
    private readonly IUnitOfWork _unitOfWork;

    public ReconcileSortingOrderHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(ReconcileSortingOrderCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            // Business Rule: Input must equal Outputs + Loss
            foreach (var line in command.Lines)
            {
                decimal totalOutput = 0;
                foreach (var output in line.Outputs)
                {
                    totalOutput += output.QuantityBase;
                }
                
                decimal expectedTotal = line.InputQuantity;
                decimal actualTotal = totalOutput + line.LossQuantity;
                
                if (Math.Abs(expectedTotal - actualTotal) > 0.001m)
                    throw new DomainException(
                        $"Reconciliation mismatch: Input {line.InputQuantity} != Outputs ({totalOutput}) + Loss ({line.LossQuantity})");
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result.Failure(ex.Message);
        }
    }
}




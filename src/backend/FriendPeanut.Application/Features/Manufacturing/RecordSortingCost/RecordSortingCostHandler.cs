using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.RecordSortingCost;

public class RecordSortingCostHandler
{
    private readonly IRepository<ProductionOrder> _poRepo;
    private readonly IUnitOfWork _unitOfWork;

    public RecordSortingCostHandler(IRepository<ProductionOrder> poRepo, IUnitOfWork unitOfWork)
    {
        _poRepo = poRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(RecordSortingCostCommand command, CancellationToken ct)
    {
        if (command.CostAmount <= 0)
            return Result<bool>.Failure("CostAmount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(command.Description))
            return Result<bool>.Failure("Description is required.");

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var po = await _poRepo.GetByIdAsync(command.ProductionOrderId, ct);
            if (po == null)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<bool>.Failure("ProductionOrder not found");
            }

            po.AddCost(command.CostAmount, command.Description.Trim());
            await _poRepo.UpdateAsync(po, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<bool>.Success(true);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure(ex.Message);
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure("An unexpected error occurred while recording sorting cost.");
        }
    }
}

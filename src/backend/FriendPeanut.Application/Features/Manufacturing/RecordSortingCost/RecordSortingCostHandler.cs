using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Production;
using FriendPeanut.Application.Common.Transactions;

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
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var po = await _poRepo.GetByIdAsync(command.ProductionOrderId, ct);
            if (po == null) return Result<bool>.Failure("ProductionOrder not found");

            // po.AddCost(command.CostAmount, command.Description);
            
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure(ex.Message);
        }
    }
}

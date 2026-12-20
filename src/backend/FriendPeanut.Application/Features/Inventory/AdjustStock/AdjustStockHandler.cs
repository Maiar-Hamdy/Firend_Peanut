using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public class AdjustStockHandler
{
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public AdjustStockHandler(IStockBalanceRepository balanceRepo, IUnitOfWork unitOfWork)
    {
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(AdjustStockCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            await _balanceRepo.LockBalanceForUpdateAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            var balance = await _balanceRepo.GetByItemWarehouseLotAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            
            if (balance == null)
            {
                if (command.AdjustmentAmount < 0)
                    return Result.Failure("Cannot adjust negative amount on non-existent balance.");
                
                balance = new StockBalance(Guid.NewGuid(), command.ItemId, command.WarehouseId, command.LotId, command.AdjustmentAmount);
                await _balanceRepo.AddAsync(balance, ct);
            }
            else
            {
                // FIXED: Use new signature with changedBy and reason
                if (command.AdjustmentAmount > 0)
                {
                    balance.AddQuantity(command.AdjustmentAmount, command.AdjustedBy, command.Reason ?? "Stock adjustment");
                }
                else if (command.AdjustmentAmount < 0)
                {
                    balance.DeductQuantity(Math.Abs(command.AdjustmentAmount), command.AdjustedBy, command.Reason ?? "Stock adjustment");
                }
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




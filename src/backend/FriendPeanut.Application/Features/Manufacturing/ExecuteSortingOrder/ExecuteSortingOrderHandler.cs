using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;

public class ExecuteSortingOrderHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<ProductionOrder> _orderRepo;
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public ExecuteSortingOrderHandler(FriendPeanut.Domain.Abstractions.IRepository<ProductionOrder> orderRepo, IStockBalanceRepository balanceRepo, IUnitOfWork unitOfWork)
    {
        _orderRepo = orderRepo;
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(ExecuteSortingOrderCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var order = await _orderRepo.GetByIdAsync(command.SortingOrderId, ct);
            if (order == null) return Result.Failure("Sorting order not found.");

            // 1. DEDUCT INPUTS
            foreach (var input in command.Inputs)
            {
                await _balanceRepo.LockBalanceForUpdateAsync(input.ItemId, command.WarehouseId, input.LotId, ct);
                var balance = await _balanceRepo.GetByItemWarehouseLotAsync(input.ItemId, command.WarehouseId, input.LotId, ct);
                
                if (balance == null) throw new DomainException($"Input item {input.ItemId} not found in stock.");
                
                // FIXED: DeductQuantity now requires (amount, changedBy, reason)
                balance.DeductQuantity(input.QuantityBase, command.ExecutedBy, $"Sorting order input - Order {command.SortingOrderId}");
            }

            // 2. ADD OUTPUTS
            foreach (var output in command.Outputs)
            {
                await _balanceRepo.LockBalanceForUpdateAsync(output.ItemId, command.WarehouseId, output.LotId, ct);
                var balance = await _balanceRepo.GetByItemWarehouseLotAsync(output.ItemId, command.WarehouseId, output.LotId, ct);
                
                if (balance == null)
                {
                    balance = new StockBalance(Guid.NewGuid(), output.ItemId, command.WarehouseId, output.LotId, output.QuantityBase);
                    await _balanceRepo.AddAsync(balance, ct);
                }
                else
                {
                    // FIXED: AddQuantity now requires (amount, changedBy, reason)
                    balance.AddQuantity(output.QuantityBase, command.ExecutedBy, $"Sorting order output - Order {command.SortingOrderId}");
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




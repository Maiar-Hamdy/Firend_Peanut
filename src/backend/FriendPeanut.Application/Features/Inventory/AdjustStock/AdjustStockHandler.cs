using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public class AdjustStockHandler
{
    private readonly IStockBalanceRepository _stockBalanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AdjustStockHandler(IStockBalanceRepository stockBalanceRepository, IUnitOfWork unitOfWork)
    {
        _stockBalanceRepository = stockBalanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(AdjustStockCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            await _stockBalanceRepository.LockBalanceForUpdateAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            
            var balance = await _stockBalanceRepository.GetByItemWarehouseLotAsync(
                command.ItemId, command.WarehouseId, command.LotId, ct);

            if (balance == null)
                return Result.Failure("Stock balance not found for this item/lot/warehouse.");

            if (command.QuantityDelta > 0)
            {
                balance.AddQuantity(command.QuantityDelta);
            }
            else
            {
                balance.DeductQuantity(Math.Abs(command.QuantityDelta), command.AllowNegative, command.Reason);
            }

            _stockBalanceRepository.Update(balance);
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

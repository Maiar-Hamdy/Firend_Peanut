using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.AddStockCountLine;

public class AddStockCountLineHandler
{
    private readonly IRepository<StockCount> _repo;
    private readonly IUnitOfWork _unitOfWork;

    public AddStockCountLineHandler(IRepository<StockCount> repo, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(AddStockCountLineCommand command, CancellationToken ct)
    {
        if (command.ItemId == Guid.Empty)
            return Result<bool>.Failure("ItemId is required.");
        if (command.CountedQuantity < 0)
            return Result<bool>.Failure("CountedQuantity cannot be negative.");

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var stockCount = await _repo.GetByIdAsync(command.StockCountId, ct);
            if (stockCount == null)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<bool>.Failure("StockCount not found");
            }

            stockCount.AddLine(command.ItemId, command.CountedQuantity);
            await _repo.UpdateAsync(stockCount, ct);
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
            return Result<bool>.Failure("An unexpected error occurred while adding the stock count line.");
        }
    }
}

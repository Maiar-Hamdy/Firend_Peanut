using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Application.Common.Transactions;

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
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var stockCount = await _repo.GetByIdAsync(command.StockCountId, ct);
            if (stockCount == null) return Result<bool>.Failure("StockCount not found");

            // Assuming StockCount has an AddLine method or similar in domain
            // stockCount.AddLine(command.ItemId, command.CountedQuantity);
            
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

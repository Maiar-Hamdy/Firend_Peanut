using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.UpdateItem;

public class UpdateItemHandler
{
    private readonly IRepository<Item> _itemRepo;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateItemHandler(IRepository<Item> itemRepo, IUnitOfWork unitOfWork)
    {
        _itemRepo = itemRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(UpdateItemCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var item = await _itemRepo.GetByIdAsync(command.ItemId, ct);
            if (item == null)
                return Result.Failure($"Item with ID {command.ItemId} not found.");

            // Use domain method to update (preserves invariants)
            item.Update(command.Code, command.NameAr, command.CategoryId, command.UpdatedBy);

            _itemRepo.Update(item);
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

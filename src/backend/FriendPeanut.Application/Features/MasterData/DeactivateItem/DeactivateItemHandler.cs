using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Specifications;

namespace FriendPeanut.Application.Features.MasterData.DeactivateItem;

public class DeactivateItemHandler
{
    private readonly IRepository<Item> _itemRepo;
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateItemHandler(
        IRepository<Item> itemRepo,
        IStockBalanceRepository balanceRepo,
        IUnitOfWork unitOfWork)
    {
        _itemRepo = itemRepo;
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(DeactivateItemCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var item = await _itemRepo.GetByIdAsync(command.ItemId, ct);
            if (item == null)
                return Result.Failure($"Item with ID {command.ItemId} not found.");

            if (!item.IsActive)
                return Result.Failure($"Item '{item.Code}' is already deactivated.");

            // Apply business rule via specification
            var spec = new CanDeactivateItemSpecification(_balanceRepo);
            var (canDeactivate, reason) = await spec.IsSatisfiedByAsync(item, ct);

            if (!canDeactivate)
                return Result.Failure(reason);

            item.Deactivate(command.DeactivatedBy, command.Reason);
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

using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.DeactivateItem;

public record DeactivateItemCommand(Guid ItemId, Guid DeactivatedByUserId, string Reason);

public class DeactivateItemValidator : AbstractValidator<DeactivateItemCommand>
{
    public DeactivateItemValidator()
    {
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.DeactivatedByUserId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class DeactivateItemHandler : ICommandHandler<DeactivateItemCommand, Result<bool>>
{
    private readonly IRepository<Item> _repo;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateItemHandler(IRepository<Item> repo, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(DeactivateItemCommand command, CancellationToken cancellationToken)
    {
        var item = await _repo.GetByIdAsync(command.ItemId, cancellationToken);
        if (item == null)
        {
            return Result<bool>.Failure("Item not found.");
        }

        if (!item.IsActive)
        {
            return Result<bool>.Failure("Item is already deactivated.");
        }

        // Deactivate the item with reason and user info
        item.Deactivate(command.Reason, command.DeactivatedByUserId.ToString());

        await _repo.UpdateAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

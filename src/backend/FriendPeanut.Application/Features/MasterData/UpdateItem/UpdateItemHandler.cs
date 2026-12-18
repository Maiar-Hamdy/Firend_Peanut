using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.UpdateItem;

public record UpdateItemCommand(Guid ItemId, string Name, string Code, Guid? CategoryId, Guid? BaseUnitId);

public class UpdateItemValidator : AbstractValidator<UpdateItemCommand>
{
    public UpdateItemValidator()
    {
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
    }
}

public class UpdateItemHandler : ICommandHandler<UpdateItemCommand, Result<bool>>
{
    private readonly IRepository<Item> _repo;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateItemHandler(IRepository<Item> repo, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(UpdateItemCommand command, CancellationToken cancellationToken)
    {
        var item = await _repo.GetByIdAsync(command.ItemId, cancellationToken);
        if (item == null) return Result<bool>.Failure("Item not found.");

        item.Name = command.Name;
        item.NameAr = command.Name;
        item.Code = command.Code;
        item.CategoryId = command.CategoryId;
        item.BaseUnitId = command.BaseUnitId;

        await _repo.UpdateAsync(item, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<bool>.Success(true);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.RecordSortingLoss;

public record RecordSortingLossCommand(Guid SortingOrderId, Guid ItemId, decimal Quantity, string Reason);

public class RecordSortingLossValidator : AbstractValidator<RecordSortingLossCommand>
{
    public RecordSortingLossValidator()
    {
        RuleFor(x => x.SortingOrderId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(255);
    }
}

public class RecordSortingLossHandler : ICommandHandler<RecordSortingLossCommand, Result<bool>>
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<ProductionLoss> _repo;
    private readonly FriendPeanut.Domain.Abstractions.IRepository<ProductionOrder> _orderRepo;

    public RecordSortingLossHandler(FriendPeanut.Domain.Abstractions.IRepository<ProductionLoss> repo, FriendPeanut.Domain.Abstractions.IRepository<ProductionOrder> orderRepo)
    {
        _repo = repo;
        _orderRepo = orderRepo;
    }

    public async Task<Result<bool>> HandleAsync(RecordSortingLossCommand command, CancellationToken cancellationToken)
    {
        var order = await _orderRepo.GetByIdAsync(command.SortingOrderId, cancellationToken);
        if (order == null) return Result<bool>.Failure("Sorting order not found.");

        var loss = new ProductionLoss
        {
            ProductionOrderId = command.SortingOrderId,
            ItemId = command.ItemId,
            Quantity = command.Quantity,
            Reason = command.Reason,
            RecordedAt = DateTime.UtcNow
        };

        await _repo.AddAsync(loss, cancellationToken);
        return Result<bool>.Success(true);
    }
}



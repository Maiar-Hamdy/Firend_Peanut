using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.CreateStockCount;

public record CreateStockCountCommand(Guid WarehouseId, string? Notes);

public class CreateStockCountValidator : AbstractValidator<CreateStockCountCommand>
{
    public CreateStockCountValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
    }
}

public class CreateStockCountHandler : ICommandHandler<CreateStockCountCommand, Result<Guid>>
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<StockCount> _repo;
    public CreateStockCountHandler(FriendPeanut.Domain.Abstractions.IRepository<StockCount> repo) => _repo = repo;

    public async Task<Result<Guid>> HandleAsync(CreateStockCountCommand command, CancellationToken cancellationToken)
    {
        var stockCount = new StockCount
        {
            WarehouseId = command.WarehouseId,
            CountDate = DateTime.UtcNow,
            Status = StockCountStatus.Draft,
            Notes = command.Notes
        };

        await _repo.AddAsync(stockCount, cancellationToken);
        return Result<Guid>.Success(stockCount.Id);
    }
}



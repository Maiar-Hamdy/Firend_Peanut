using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.CreateSortingOrder;

public record CreateSortingOrderCommand(
    Guid FactoryId,
    Guid WarehouseId,
    string? Notes,
    string ResponsibleUserId,
    string CreatedBy
);

public class CreateSortingOrderHandler : ICommandHandler<CreateSortingOrderCommand, Result<Guid>>
{
    private readonly IRepository<ProductionOrder> _repo;
    private readonly IUnitOfWork _unitOfWork;

    public CreateSortingOrderHandler(IRepository<ProductionOrder> repo, IUnitOfWork unitOfWork)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(CreateSortingOrderCommand command, CancellationToken cancellationToken)
    {
        var orderId = Guid.NewGuid();
        var orderNumber = $"SORT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8)}";
        var orderDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var notes = command.Notes ?? string.Empty;

        var order = new ProductionOrder(
            orderId,
            orderNumber,
            command.FactoryId,
            orderDate,
            command.WarehouseId,
            notes
        );

        await _repo.AddAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<Guid>.Success(orderId);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.CreateSortingOrder;

public class CreateSortingOrderHandler
{
    private readonly IRepository<ProductionOrder> _orderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateSortingOrderHandler(IRepository<ProductionOrder> orderRepository, IUnitOfWork unitOfWork)
    {
        _orderRepository = orderRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(CreateSortingOrderCommand command, CancellationToken ct)
    {
        try
        {
            var orderId = Guid.NewGuid();
            var order = new ProductionOrder(
                orderId, 
                $"SORT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8]}", 
                command.DocumentDate, 
                command.CreatedBy, 
                command.FactoryId, 
                command.ResponsibleUserId);

            await _orderRepository.AddAsync(order, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return Result<Guid>.Success(orderId);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}

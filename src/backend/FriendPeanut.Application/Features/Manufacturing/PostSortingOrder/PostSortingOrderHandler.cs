using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;

public class PostSortingOrderHandler
{
    private readonly IRepository<ProductionOrder> _orderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public PostSortingOrderHandler(IRepository<ProductionOrder> orderRepository, IUnitOfWork unitOfWork)
    {
        _orderRepository = orderRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(PostSortingOrderCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var order = await _orderRepository.GetByIdAsync(command.SortingOrderId, ct);
            if (order == null)
                return Result.Failure("Sorting order not found.");

            if (order.Status != DocumentStatus.Approved)
                return Result.Failure($"Only APPROVED orders can be posted. Current status: {order.Status}");

            order.Post(command.PostedBy);
            _orderRepository.Update(order);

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

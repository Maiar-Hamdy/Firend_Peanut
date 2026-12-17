using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrderAtomic;

public record PostSortingOrderAtomicCommand(Guid SortingOrderId);

public class PostSortingOrderAtomicHandler : ICommandHandler<PostSortingOrderAtomicCommand, Result<bool>>
{
    private readonly IRepository<ProductionOrder> _orderRepo;
    private readonly IRepository<StockDocument> _stockDocRepo;
    private readonly IUnitOfWork _unitOfWork;

    public PostSortingOrderAtomicHandler(
        IRepository<ProductionOrder> orderRepo,
        IRepository<StockDocument> stockDocRepo,
        IUnitOfWork unitOfWork)
    {
        _orderRepo = orderRepo;
        _stockDocRepo = stockDocRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(PostSortingOrderAtomicCommand command, CancellationToken cancellationToken)
    {
        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            var order = await _orderRepo.GetByIdAsync(command.SortingOrderId, cancellationToken);
            if (order == null) return Result<bool>.Failure("Order not found.");

            var issueDoc = new StockDocument(
                Guid.NewGuid(),
                StockDocumentType.Issue,
                order.Id,
                "ProductionOrder",
                Guid.Empty,
                DateOnly.FromDateTime(DateTime.UtcNow)
            );
            await _stockDocRepo.AddAsync(issueDoc, cancellationToken);

            var receiptDoc = new StockDocument(
                Guid.NewGuid(),
                StockDocumentType.Receipt,
                order.Id,
                "ProductionOrder",
                Guid.Empty,
                DateOnly.FromDateTime(DateTime.UtcNow)
            );
            await _stockDocRepo.AddAsync(receiptDoc, cancellationToken);

            order.MarkAsPosted();
            await _orderRepo.UpdateAsync(order, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Result<bool>.Failure($"Atomic posting failed: {ex.Message}");
        }
    }
}


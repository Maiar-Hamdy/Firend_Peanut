using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrderAtomic
{
    public record PostSortingOrderAtomicCommand(Guid SortingOrderId, Guid ExecutedByUserId);

    public class PostSortingOrderAtomicHandler : ICommandHandler<PostSortingOrderAtomicCommand, Result<bool>>
    {
        private readonly IApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;

        public PostSortingOrderAtomicHandler(IApplicationDbContext context, IUnitOfWork unitOfWork)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public async Task<Result<bool>> HandleAsync(PostSortingOrderAtomicCommand command, CancellationToken cancellationToken)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync(cancellationToken);

                var order = await _context.ProductionOrders
                    .Include(o => o.Inputs)
                    .Include(o => o.Outputs)
                    .FirstOrDefaultAsync(o => o.Id == command.SortingOrderId, cancellationToken);

                if (order == null)
                {
                    return Result<bool>.Failure("ProductionOrder not found.");
                }

                if (order.Status == DocumentStatus.Posted)
                {
                    return Result<bool>.Failure("Order is already posted. Idempotency check triggered.");
                }

                // 1. Deduct Input Quantities (Raw Materials)
                foreach (var input in order.Inputs)
                {
                    var balance = await _context.StockBalances
                        .FirstOrDefaultAsync(b => b.ItemId == input.ItemId && 
                                                  b.WarehouseId == input.WarehouseId && 
                                                  b.LotId == input.LotId, cancellationToken);

                    if (balance == null)
                    {
                        return Result<bool>.Failure($"Stock balance not found for input item {input.ItemId} in warehouse {input.WarehouseId}.");
                    }

                    // Domain-driven: Let the aggregate enforce business rules (throws DomainException if insufficient)
                    balance.DeductQuantity(input.Quantity, command.ExecutedByUserId, $"Production Order {order.Id} Input Deduction");
                }

                // 2. Add Output Quantities (Finished Goods)
                foreach (var output in order.Outputs)
                {
                    var balance = await _context.StockBalances
                        .FirstOrDefaultAsync(b => b.ItemId == output.ItemId && 
                                                  b.WarehouseId == output.WarehouseId && 
                                                  b.LotId == output.LotId, cancellationToken);

                    if (balance == null)
                    {
                        balance = new StockBalance(Guid.NewGuid(), output.ItemId, output.WarehouseId, output.LotId, 0m);
                        _context.StockBalances.Add(balance);
                    }

                    balance.AddQuantity(output.Quantity, command.ExecutedByUserId, $"Production Order {order.Id} Output Addition");
                }

                // 3. Mark Order as Posted
                order.MarkAsPosted();
                _context.ProductionOrders.Update(order);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                return Result<bool>.Success(true);
            }
            catch (DomainException ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result<bool>.Failure($"Domain rule violated: {ex.Message}");
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result<bool>.Failure($"Atomic posting failed: {ex.Message}");
            }
        }
    }
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;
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
        private readonly IAtomicPostingKernel _atomicKernel;

        public PostSortingOrderAtomicHandler(
            IApplicationDbContext context, 
            IUnitOfWork unitOfWork,
            IAtomicPostingKernel atomicKernel)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _atomicKernel = atomicKernel ?? throw new ArgumentNullException(nameof(atomicKernel));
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
                    return Result<bool>.Failure("F1-07: تشغيلة الفرز غير موجودة");
                }

                if (order.Status == DocumentStatus.Posted)
                {
                    return Result<bool>.Failure("F1-07: التشغيلة منشورة مسبقاً. تم تفعيل فحص التكرار (Idempotency).");
                }

                // F1-07: Create Issue Document for Inputs (Raw Materials)
                var issueDoc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Issue,
                    order.Id,
                    $"SORTING-INPUT-{order.OrderNumber}",
                    order.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );

                foreach (var input in order.Inputs)
                {
                    issueDoc.Lines.Add(new StockDocumentLine(issueDoc.Id, input.ItemId, input.Quantity));
                }
                _context.StockDocuments.Add(issueDoc);

                // F1-07: Create Receipt Document for Outputs (Finished Goods)
                var receiptDoc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Receipt,
                    order.Id,
                    $"SORTING-OUTPUT-{order.OrderNumber}",
                    order.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );

                foreach (var output in order.Outputs)
                {
                    receiptDoc.Lines.Add(new StockDocumentLine(receiptDoc.Id, output.ItemId, output.Quantity));
                }
                _context.StockDocuments.Add(receiptDoc);

                await _unitOfWork.SaveChangesAsync(cancellationToken);

                // F1-07: RED LINE - Use Atomic Kernel to post documents and update ledger/balances atomically
                // This ensures no direct balance modification and preserves decimal precision.
                await _atomicKernel.PostDocumentAsync(issueDoc.Id, command.ExecutedByUserId, cancellationToken);
                await _atomicKernel.PostDocumentAsync(receiptDoc.Id, command.ExecutedByUserId, cancellationToken);

                order.MarkAsPosted();
                _context.ProductionOrders.Update(order);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                return Result<bool>.Success(true);
            }
            catch (DomainException ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result<bool>.Failure($"F1-07: انتهاك قاعدة عمل: {ex.Message}");
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result<bool>.Failure($"F1-07: فشل النشر الذري: {ex.Message}");
            }
        }
    }
}

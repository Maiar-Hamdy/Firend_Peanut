using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Services;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrderAtomic;

public record PostSortingOrderAtomicCommand(Guid SortingOrderId, Guid ExecutedByUserId);

public class PostSortingOrderAtomicHandler : ICommandHandler<PostSortingOrderAtomicCommand, Result<bool>>
{
    private readonly IApplicationDbContext _context;
    private readonly IAtomicPostingKernel _atomicKernel;
    private readonly ITransactionManager _transactionManager;

    public PostSortingOrderAtomicHandler(
        IApplicationDbContext context,
        IAtomicPostingKernel atomicKernel,
        ITransactionManager transactionManager)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _atomicKernel = atomicKernel ?? throw new ArgumentNullException(nameof(atomicKernel));
        _transactionManager = transactionManager ?? throw new ArgumentNullException(nameof(transactionManager));
    }

    public async Task<Result<bool>> HandleAsync(PostSortingOrderAtomicCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await _transactionManager.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var order = await _context.ProductionOrders
                .Include(o => o.Inputs)
                .Include(o => o.Outputs)
                .FirstOrDefaultAsync(o => o.Id == command.SortingOrderId, cancellationToken);

            if (order == null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<bool>.Failure("F1-07: تشغيلة الفرز غير موجودة");
            }

            if (order.Status == DocumentStatus.Posted)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<bool>.Failure("F1-07: التشغيلة منشورة مسبقاً. تم تفعيل فحص التكرار (Idempotency).");
            }

            if (order.Status != DocumentStatus.Completed)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<bool>.Failure("F1-07: لا يمكن نشر تشغيلة غير مكتملة.");
            }

            // MFG-02: Atomically post the sorting order through the standard Atomic Posting Kernel
            await _atomicKernel.PostDocumentAsync(order.Id, command.ExecutedByUserId, cancellationToken);

            // Mark order as posted
            order.MarkAsPosted();
            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<bool>.Failure($"F1-07: فشل نشر تشغيلة الفرز: {ex.Message}");
        }
    }
}

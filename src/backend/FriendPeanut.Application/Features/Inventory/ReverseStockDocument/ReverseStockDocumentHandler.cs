using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.ReverseStockDocument;

public record ReverseStockDocumentCommand(Guid OriginalDocumentId, Guid ReversedByUserId, string Reason);

public class ReverseStockDocumentHandler : ICommandHandler<ReverseStockDocumentCommand, Result<bool>>
{
    private readonly IRepository<StockDocument> _repo;
    private readonly IAtomicPostingKernel _atomicKernel;
    private readonly IUnitOfWork _unitOfWork;

    public ReverseStockDocumentHandler(
        IRepository<StockDocument> repo, 
        IAtomicPostingKernel atomicKernel, 
        IUnitOfWork unitOfWork)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _atomicKernel = atomicKernel ?? throw new ArgumentNullException(nameof(atomicKernel));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<Result<bool>> HandleAsync(ReverseStockDocumentCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Result<bool>.Failure("INV-13: سبب الإلغاء مطلوب");
        }

        var document = await _repo.GetByIdAsync(command.OriginalDocumentId, cancellationToken);
        if (document == null) 
            return Result<bool>.Failure("INV-13: المستند غير موجود");

        if (document.Status != DocumentStatus.Posted)
            return Result<bool>.Failure("INV-13: يمكن فقط عكس المستندات المنشورة (Posted)");

        try
        {
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

            // INV-13: RED LINE - Use Atomic Kernel to create immutable reversal ledger entries
            // Original entries are NEVER modified or deleted.
            await _atomicKernel.ReverseDocumentAsync(
                command.OriginalDocumentId, 
                command.ReversedByUserId, 
                command.Reason, 
                cancellationToken);

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Result<bool>.Failure($"INV-13: {ex.Message}");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Result<bool>.Failure($"INV-13: فشل عكس المستند: {ex.Message}");
        }
    }
}

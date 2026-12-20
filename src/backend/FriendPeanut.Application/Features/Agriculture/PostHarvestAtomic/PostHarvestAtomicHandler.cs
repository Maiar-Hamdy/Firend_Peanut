using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Application.Features.Agriculture.PostHarvestAtomic;

public record PostHarvestAtomicCommand(Guid HarvestReceiptId, Guid PostedBy);

/// <summary>
/// AGR-03: Atomically posts a harvest receipt through the stock posting kernel.
/// Ensures that when a harvest is posted, inventory is atomically updated.
/// </summary>
public class PostHarvestAtomicHandler : ICommandHandler<PostHarvestAtomicCommand, Result<bool>>
{
    private readonly IRepository<HarvestReceipt> _harvestRepo;
    private readonly IAtomicPostingKernel _atomicKernel;
    private readonly ITransactionManager _transactionManager;

    public PostHarvestAtomicHandler(
        IRepository<HarvestReceipt> harvestRepo,
        IAtomicPostingKernel atomicKernel,
        ITransactionManager transactionManager)
    {
        _harvestRepo = harvestRepo ?? throw new ArgumentNullException(nameof(harvestRepo));
        _atomicKernel = atomicKernel ?? throw new ArgumentNullException(nameof(atomicKernel));
        _transactionManager = transactionManager ?? throw new ArgumentNullException(nameof(transactionManager));
    }

    public async Task<Result<bool>> HandleAsync(PostHarvestAtomicCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await _transactionManager.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            var harvest = await _harvestRepo.GetByIdAsync(command.HarvestReceiptId, cancellationToken);

            if (harvest == null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<bool>.Failure("AGR-03: Harvest receipt not found.");
            }

            if (harvest.Status == DocumentStatus.Posted)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<bool>.Failure("AGR-03: Harvest already posted (idempotent).");
            }

            if (harvest.StockDocumentId == null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<bool>.Failure("AGR-03: Harvest receipt has no linked stock document.");
            }

            // AGR-03: Atomically post the stock document through the kernel
            await _atomicKernel.PostDocumentAsync(harvest.StockDocumentId.Value, command.PostedBy, cancellationToken);

            // Mark harvest as posted using the base Document method
            harvest.Post(command.PostedBy);
            await _harvestRepo.UpdateAsync(harvest, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<bool>.Failure($"AGR-03: Failed to post harvest: {ex.Message}");
        }
    }
}

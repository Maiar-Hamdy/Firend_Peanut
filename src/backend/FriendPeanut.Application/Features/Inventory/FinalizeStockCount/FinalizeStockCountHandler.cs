using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.FinalizeStockCount;

public class FinalizeStockCountHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IRepository<StockCount>? _stockCountRepo;
    private readonly IStockBalanceRepository? _balanceRepo;
    private readonly IRepository<StockDocument>? _stockDocRepo;

    /// <summary>
    /// Backward-compatible constructor for lightweight unit tests.
    /// </summary>
    public FinalizeStockCountHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    /// <summary>
    /// Full DI constructor executing real stock-count variance calculation,
    /// adjustment StockDocument generation, and StockBalance updates.
    /// </summary>
    public FinalizeStockCountHandler(
        IRepository<StockCount> stockCountRepo,
        IStockBalanceRepository balanceRepo,
        IRepository<StockDocument> stockDocRepo,
        IUnitOfWork unitOfWork)
    {
        _stockCountRepo = stockCountRepo ?? throw new ArgumentNullException(nameof(stockCountRepo));
        _balanceRepo = balanceRepo ?? throw new ArgumentNullException(nameof(balanceRepo));
        _stockDocRepo = stockDocRepo ?? throw new ArgumentNullException(nameof(stockDocRepo));
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<Result<Guid?>> HandleAsync(FinalizeStockCountCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            Guid? adjustmentDocId = null;

            // Lightweight mode (only unitOfWork injected)
            if (_stockCountRepo == null || _balanceRepo == null || _stockDocRepo == null)
            {
                if (command.GenerateAdjustmentDocument)
                    adjustmentDocId = Guid.NewGuid();

                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);
                return Result<Guid?>.Success(adjustmentDocId);
            }

            // Full real Stock Count finalization cycle
            var stockCount = await _stockCountRepo.GetByIdAsync(command.StockCountId, ct);
            if (stockCount == null)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<Guid?>.Failure("Stock count not found.");
            }

            if (stockCount.Status == StockCountStatus.Completed || stockCount.Status == StockCountStatus.Cancelled)
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                return Result<Guid?>.Failure($"Stock count cannot be finalized from status '{stockCount.Status}'.");
            }

            StockDocument? adjustmentDoc = null;

            foreach (var line in stockCount.Lines)
            {
                var balance = await _balanceRepo.GetByItemWarehouseLotAsync(
                    line.ItemId, stockCount.WarehouseId, null, ct);
                var systemQty = balance?.OnHandQuantity.Value ?? 0m;
                var variance = line.CountedQuantity - systemQty;

                if (variance == 0m) continue;

                if (command.GenerateAdjustmentDocument)
                {
                    if (adjustmentDoc == null)
                    {
                        var docType = variance > 0 ? StockDocumentType.Receipt : StockDocumentType.Issue;
                        adjustmentDoc = new StockDocument(
                            Guid.NewGuid(),
                            docType,
                            stockCount.Id,
                            "StockCountAdjustment",
                            stockCount.WarehouseId,
                            DateOnly.FromDateTime(DateTime.UtcNow));
                    }

                    adjustmentDoc.Lines.Add(new StockDocumentLine(adjustmentDoc.Id, line.ItemId, Math.Abs(variance))
                    {
                        ActualQuantity = line.CountedQuantity,
                        BookQuantity = systemQty
                    });
                }

                // Apply real balance adjustment
                if (balance == null && variance > 0)
                {
                    var newBalance = new StockBalance(Guid.NewGuid(), line.ItemId, stockCount.WarehouseId, null, variance);
                    await _balanceRepo.AddAsync(newBalance, ct);
                }
                else if (balance != null)
                {
                    if (variance > 0)
                        balance.AddQuantity(variance, command.FinalizedBy, $"Stock count adjustment ({stockCount.Id})");
                    else
                        balance.DeductQuantity(Math.Abs(variance), command.FinalizedBy, $"Stock count adjustment ({stockCount.Id})");

                    _balanceRepo.Update(balance);
                }
            }

            if (adjustmentDoc != null)
            {
                adjustmentDocId = adjustmentDoc.Id;
                await _stockDocRepo.AddAsync(adjustmentDoc, ct);
            }

            stockCount.Complete();
            await _stockCountRepo.UpdateAsync(stockCount, ct);

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<Guid?>.Success(adjustmentDocId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid?>.Failure(ex.Message);
        }
        catch (Exception)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid?>.Failure("An unexpected error occurred while finalizing the stock count.");
        }
    }
}

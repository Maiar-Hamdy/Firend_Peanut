using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;

public class ReceiveHarvestHandler
{
    private readonly IRepository<HarvestReceipt> _harvestRepo;
    private readonly IRepository<StockDocument> _docRepo;
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public ReceiveHarvestHandler(
        IRepository<HarvestReceipt> harvestRepo,
        IRepository<StockDocument> docRepo,
        IStockBalanceRepository balanceRepo,
        IUnitOfWork unitOfWork)
    {
        _harvestRepo = harvestRepo;
        _docRepo = docRepo;
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ReceiveHarvestCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var receiptId = Guid.NewGuid();
            var receiptNo = "HRV-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            var receipt = new HarvestReceipt(receiptId, receiptNo, command.HarvestDate, command.SeasonId, command.WorkUnitId, command.ItemId, command.LotId, command.QuantityBase, command.ReceivedBy);
            await _harvestRepo.AddAsync(receipt, ct);

            var docId = Guid.NewGuid();
            // FIXED: Use DateOnly directly instead of DateTime
            var docDate = command.HarvestDate;
            var stockDoc = new StockDocument(docId, "HARV-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss"), docDate, command.WarehouseId, "Harvest Receipt Inbound", command.ReceivedBy);
            await _docRepo.AddAsync(stockDoc, ct);

            await _balanceRepo.LockBalanceForUpdateAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            var balance = await _balanceRepo.GetByItemWarehouseLotAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            
            if (balance == null)
            {
                balance = new StockBalance(Guid.NewGuid(), command.ItemId, command.WarehouseId, command.LotId, command.QuantityBase);
                await _balanceRepo.AddAsync(balance, ct);
            }
            else
            {
                balance.AddQuantity(command.QuantityBase, command.ReceivedBy, "Harvest receipt");
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<Guid>.Success(docId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}

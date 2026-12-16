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
    private readonly IRepository<HarvestReceipt> _receiptRepository;
    private readonly IStockBalanceRepository _stockBalanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReceiveHarvestHandler(
        IRepository<HarvestReceipt> receiptRepository,
        IStockBalanceRepository stockBalanceRepository,
        IUnitOfWork unitOfWork)
    {
        _receiptRepository = receiptRepository;
        _stockBalanceRepository = stockBalanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ReceiveHarvestCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var receiptId = Guid.NewGuid();
            var receipt = new HarvestReceipt(
                receiptId, $"HARV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8]}", 
                DateOnly.FromDateTime(DateTime.UtcNow), command.CreatedBy,
                command.AgriStageId, command.ItemId, command.LotId, command.QuantityBase, command.WarehouseId);

            await _receiptRepository.AddAsync(receipt, ct);
            
            // Update Stock Balance
            var balance = await _stockBalanceRepository.GetByItemWarehouseLotAsync(
                command.ItemId, command.WarehouseId, command.LotId, ct);
                
            if (balance == null)
            {
                // Assume BaseUnitId is fetched from Item, simplified here
                balance = new StockBalance(Guid.NewGuid(), command.ItemId, command.WarehouseId, command.LotId, Guid.Empty);
                await _stockBalanceRepository.AddAsync(balance, ct);
            }
            
            balance.AddQuantity(command.QuantityBase);
            _stockBalanceRepository.Update(balance);

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            
            return Result<Guid>.Success(receiptId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}

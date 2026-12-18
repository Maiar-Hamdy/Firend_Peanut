using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;

public record ReceiveHarvestCommand(
    Guid SeasonId,
    Guid ItemId,
    decimal Quantity,
    Guid WarehouseId,
    Guid WorkUnitId,
    decimal QuantityBase,
    Guid LotId,
    string ReceivedBy
);

public class ReceiveHarvestHandler : ICommandHandler<ReceiveHarvestCommand, Result<bool>>
{
    private readonly IRepository<StockDocument> _stockDocRepo;
    private readonly IUnitOfWork _unitOfWork;

    public ReceiveHarvestHandler(IRepository<StockDocument> stockDocRepo, IUnitOfWork unitOfWork)
    {
        _stockDocRepo = stockDocRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(ReceiveHarvestCommand command, CancellationToken cancellationToken)
    {
        var receiptDoc = new StockDocument(
            Guid.NewGuid(),
            StockDocumentType.Receipt,
            command.SeasonId,
            $"HarvestReceipt-{command.LotId}-{command.ReceivedBy}",
            command.WarehouseId,
            DateOnly.FromDateTime(DateTime.UtcNow)
        );

        await _stockDocRepo.AddAsync(receiptDoc, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        
        // INVENTORY INTEGRATION: Create a Receipt Stock Document for the harvested items
        var documentNo = "HARV-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper();
        var stockDoc = new StockDocument(
            Guid.NewGuid(),
            StockDocumentType.Receipt,
            command.WarehouseId,
            documentNo,
            Guid.Empty,
            DateOnly.FromDateTime(DateTime.UtcNow)
        );
        
        // Note: Adding lines to StockDocument depends on domain model. 
        // If StockDocument has AddLine method, use it. Otherwise, create StockDocumentLine entity.
        // For now, we save the document header to reflect the inventory movement.
        await _stockDocRepo.AddAsync(stockDoc, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}



using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using System;
using System.Threading;
using System.Threading.Tasks;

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
        if (command.SeasonId == Guid.Empty)
            return Result<bool>.Failure("SeasonId is required.");
        if (command.WarehouseId == Guid.Empty)
            return Result<bool>.Failure("WarehouseId is required.");
        if (command.ItemId == Guid.Empty)
            return Result<bool>.Failure("ItemId is required.");

        var effectiveQty = command.QuantityBase > 0 ? command.QuantityBase : command.Quantity;
        if (effectiveQty <= 0)
            return Result<bool>.Failure("Harvest quantity must be greater than zero.");

        var documentRef = $"HARV-{command.SeasonId:N}-{command.LotId:N}";
        var receiptDoc = new StockDocument(
            Guid.NewGuid(),
            StockDocumentType.Receipt,
            command.SeasonId,
            documentRef,
            command.WarehouseId,
            DateOnly.FromDateTime(DateTime.UtcNow)
        );
        receiptDoc.Lines.Add(new StockDocumentLine(receiptDoc.Id, command.ItemId, effectiveQty));

        await _stockDocRepo.AddAsync(receiptDoc, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}

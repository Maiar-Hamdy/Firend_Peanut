using System;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.ExternalProduction;

/// <summary>MFG-07: Executes an external/subcontracted production run on a ProductionOrder.</summary>
public class ExecuteExternalProductionHandler
{
    private readonly IRepository<ProductionOrder> _repo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger? _logger;
    private readonly IRunPathGuard? _runPathGuard;

    public ExecuteExternalProductionHandler(IRepository<ProductionOrder> repo, IUnitOfWork unitOfWork, ILogger<ExecuteExternalProductionHandler>? logger = null,
        IRunPathGuard? runPathGuard = null)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _runPathGuard = runPathGuard;
    }

    public async Task<Result<bool>> HandleAsync(ExecuteExternalProductionCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(cmd.VendorName))
            return Result<bool>.Failure("VendorName is required for external production.");
        if (cmd.InputQuantity <= 0 || cmd.OutputQuantity <= 0)
            return Result<bool>.Failure("Input and output quantities must be greater than zero.");
        if (cmd.LossQuantity < 0)
            return Result<bool>.Failure("Loss quantity cannot be negative.");
        if (cmd.VendorServiceFee < 0)
            return Result<bool>.Failure("VendorServiceFee cannot be negative.");
        if (cmd.OutputQuantity + cmd.LossQuantity > cmd.InputQuantity)
            return Result<bool>.Failure("Output plus loss cannot exceed input quantity.");

        if (_runPathGuard is not null)
        {
            var runError = await _runPathGuard.ValidateAsync(
                cmd.RunCode, FriendPeanut.Domain.Production.FixedRunCatalog.Find(cmd.RunCode ?? string.Empty)?.Factory ?? 0, new[] { cmd.InputItemId }, new[] { cmd.OutputItemId }, true, ct);
            if (runError is not null) return Result<bool>.Failure(runError);
        }

        var order = await _repo.GetByIdAsync(cmd.ProductionOrderId, ct);
        if (order == null) return Result<bool>.Failure("ProductionOrder not found.");

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            order.StartProduction();
            order.AddInput(cmd.InputItemId, cmd.WarehouseId, cmd.LotId, cmd.InputQuantity);
            order.AddOutput(cmd.OutputItemId, cmd.WarehouseId, cmd.LotId, cmd.OutputQuantity);
            if (cmd.LossQuantity > 0)
                order.RecordLoss(cmd.InputItemId, cmd.LossQuantity, $"External processing loss ({cmd.VendorName.Trim()})");
            if (cmd.VendorServiceFee > 0)
                order.AddCost(cmd.VendorServiceFee, $"External fee: {cmd.VendorName.Trim()}", "OTHER", cmd.Currency);
            order.MarkAsCompleted();

            await _repo.UpdateAsync(order, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<bool>.Success(true);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unexpected failure executing production order {ProductionOrderId}.", cmd.ProductionOrderId);
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure("Unexpected error while executing external production order.");
        }
    }
}

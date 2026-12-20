using System;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.Peeling;

/// <summary>MFG-04: Executes a peanut peeling stage on a ProductionOrder.</summary>
public class ExecutePeelingOrderHandler
{
    private readonly IRepository<ProductionOrder> _repo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger? _logger;
    private readonly IRunPathGuard? _runPathGuard;
    private readonly IProductionStockPoster? _stockPoster;

    public ExecutePeelingOrderHandler(IRepository<ProductionOrder> repo, IUnitOfWork unitOfWork, ILogger<ExecutePeelingOrderHandler>? logger = null,
        IProductionStockPoster? stockPoster = null,
        IRunPathGuard? runPathGuard = null)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _runPathGuard = runPathGuard;
        _stockPoster = stockPoster;
    }

    public async Task<Result<bool>> HandleAsync(ExecutePeelingOrderCommand cmd, CancellationToken ct)
    {
        if (cmd.InputQuantity <= 0 || cmd.OutputQuantity <= 0)
            return Result<bool>.Failure("Input and output quantities must be greater than zero.");
        if (cmd.ShellLossQuantity < 0)
            return Result<bool>.Failure("Shell loss quantity cannot be negative.");
        if (cmd.OutputQuantity + cmd.ShellLossQuantity > cmd.InputQuantity)
            return Result<bool>.Failure("Output plus shell loss cannot exceed input quantity.");

        if (_runPathGuard is not null)
        {
            var runError = await _runPathGuard.ValidateAsync(
                cmd.RunCode, 2, new[] { cmd.InputItemId }, new[] { cmd.OutputItemId }, false, ct);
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
            if (cmd.ShellLossQuantity > 0)
                order.RecordLoss(cmd.InputItemId, cmd.ShellLossQuantity, "Peeling shell loss");
            if (cmd.LaborCost > 0)
                order.AddCost(cmd.LaborCost, "Peeling labor cost", "LABOR", cmd.Currency);
            order.MarkAsCompleted();

            if (_stockPoster is not null)
            {
                // Persist inputs/outputs first so the generated stock documents trace to them,
                // then post through the kernel inside this same transaction (MFG-08).
                await _repo.UpdateAsync(order, ct);
                await _unitOfWork.SaveChangesAsync(ct);
                await _stockPoster.PostAsync(order, Guid.Empty, ct);
                order.MarkAsPosted();
            }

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
        catch (FriendPeanut.Domain.Exceptions.DomainException ex)
        {
            // Posting-kernel business rule (e.g. insufficient stock): safe, user-facing message.
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure(ex.Message);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Unexpected failure executing production order {ProductionOrderId}.", cmd.ProductionOrderId);
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure("Unexpected error while executing peeling order.");
        }
    }
}

using System;
using Microsoft.Extensions.Logging;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.Cracking;

/// <summary>MFG-05: Executes a peanut cracking/shelling stage on a ProductionOrder.</summary>
public class ExecuteCrackingOrderHandler
{
    private readonly IRepository<ProductionOrder> _repo;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger? _logger;
    private readonly IRunPathGuard? _runPathGuard;
    private readonly IProductionStockPoster? _stockPoster;

    public ExecuteCrackingOrderHandler(IRepository<ProductionOrder> repo, IUnitOfWork unitOfWork, ILogger<ExecuteCrackingOrderHandler>? logger = null,
        IProductionStockPoster? stockPoster = null,
        IRunPathGuard? runPathGuard = null)
    {
        _repo = repo;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _runPathGuard = runPathGuard;
        _stockPoster = stockPoster;
    }

    public async Task<Result<bool>> HandleAsync(ExecuteCrackingOrderCommand cmd, CancellationToken ct)
    {
        if (cmd.InputQuantity <= 0 || cmd.KernelOutputQuantity <= 0)
            return Result<bool>.Failure("Input and kernel output quantities must be greater than zero.");
        if (cmd.WasteLossQuantity < 0)
            return Result<bool>.Failure("Waste loss quantity cannot be negative.");
        if (cmd.KernelOutputQuantity + cmd.WasteLossQuantity > cmd.InputQuantity)
            return Result<bool>.Failure("Kernel output plus waste loss cannot exceed input quantity.");

        if (_runPathGuard is not null)
        {
            var runError = await _runPathGuard.ValidateAsync(
                cmd.RunCode, 3, new[] { cmd.InputItemId }, new[] { cmd.KernelOutputItemId }, false, ct);
            if (runError is not null) return Result<bool>.Failure(runError);
        }

        var order = await _repo.GetByIdAsync(cmd.ProductionOrderId, ct);
        if (order == null) return Result<bool>.Failure("ProductionOrder not found.");

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            order.StartProduction();
            order.AddInput(cmd.InputItemId, cmd.WarehouseId, cmd.LotId, cmd.InputQuantity);
            order.AddOutput(cmd.KernelOutputItemId, cmd.WarehouseId, cmd.LotId, cmd.KernelOutputQuantity);
            if (cmd.WasteLossQuantity > 0)
                order.RecordLoss(cmd.InputItemId, cmd.WasteLossQuantity, "Cracking waste loss");
            if (cmd.EnergyCost > 0)
                order.AddCost(cmd.EnergyCost, "Cracking energy cost", "ENERGY", cmd.Currency);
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
            return Result<bool>.Failure("Unexpected error while executing cracking order.");
        }
    }
}

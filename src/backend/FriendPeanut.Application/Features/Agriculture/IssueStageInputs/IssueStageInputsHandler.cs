using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Agriculture.IssueStageInputs;

public class IssueStageInputsHandler
{
    private readonly IStockBalanceRepository _stockBalanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public IssueStageInputsHandler(IStockBalanceRepository stockBalanceRepository, IUnitOfWork unitOfWork)
    {
        _stockBalanceRepository = stockBalanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(IssueStageInputsCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var balance = await _stockBalanceRepository.GetByItemWarehouseLotAsync(
                command.ItemId, Guid.Empty, command.LotId, ct);
                
            if (balance == null)
                return Result.Failure("Stock balance not found.");

            balance.DeductQuantity(command.QuantityBase, Guid.Empty, "Stage input issue");
            _stockBalanceRepository.Update(balance);

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result.Failure(ex.Message);
        }
    }
}








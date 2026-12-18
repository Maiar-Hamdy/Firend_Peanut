using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.ReturnStock;

public class ReturnStockHandler
{
    private readonly IStockBalanceRepository _stockBalanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReturnStockHandler(IStockBalanceRepository stockBalanceRepository, IUnitOfWork unitOfWork)
    {
        _stockBalanceRepository = stockBalanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ReturnStockCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var returnId = Guid.NewGuid();
            // Business logic: Create return document and adjust stock
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<Guid>.Success(returnId);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}





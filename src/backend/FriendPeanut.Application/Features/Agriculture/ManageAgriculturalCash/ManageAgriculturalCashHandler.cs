using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Agriculture.ManageAgriculturalCash;

public class ManageAgriculturalCashHandler
{
    private readonly IUnitOfWork _unitOfWork;

    public ManageAgriculturalCashHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(ManageAgriculturalCashCommand command, CancellationToken ct)
    {
        try
        {
            var transactionId = Guid.NewGuid();
            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(transactionId);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}




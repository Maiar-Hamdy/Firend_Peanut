using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Agriculture.RecordEquipmentUsage;

public class RecordEquipmentUsageHandler
{
    private readonly IUnitOfWork _unitOfWork;

    public RecordEquipmentUsageHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(RecordEquipmentUsageCommand command, CancellationToken ct)
    {
        try
        {
            // Business logic: Record equipment usage and link to expense
            var usageId = Guid.NewGuid();
            await _unitOfWork.SaveChangesAsync(ct);
            return Result<Guid>.Success(usageId);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}




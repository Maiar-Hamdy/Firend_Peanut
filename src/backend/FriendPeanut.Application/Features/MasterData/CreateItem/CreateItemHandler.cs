using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.CreateItem;

public class CreateItemHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<Item> _itemRepo;
    private readonly IUnitOfWork _unitOfWork;

    public CreateItemHandler(FriendPeanut.Domain.Abstractions.IRepository<Item> itemRepo, IUnitOfWork unitOfWork)
    {
        _itemRepo = itemRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> HandleAsync(CreateItemCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            // FIXED: Added CategoryId as 4th parameter
            var item = new Item(
                Guid.NewGuid(), 
                command.Code, 
                command.NameAr,
                command.CategoryId // FIXED: Added missing parameter
            );

            await _itemRepo.AddAsync(item, ct);
            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);

            return Result<Guid>.Success(item.Id);
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<Guid>.Failure(ex.Message);
        }
    }
}




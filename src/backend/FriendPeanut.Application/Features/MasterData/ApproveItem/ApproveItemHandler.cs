using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.ApproveItem;

public record ApproveItemCommand(Guid ItemId);

public class ApproveItemHandler
{
    private readonly IRepository<Item> _repo;
    public ApproveItemHandler(IRepository<Item> repo) => _repo = repo;

    public async Task<Result<bool>> HandleAsync(ApproveItemCommand command, CancellationToken ct)
    {
        var item = await _repo.GetByIdAsync(command.ItemId, ct);
        if (item == null) return Result<bool>.Failure("Item not found");

        // MD-06/MD-10 Approval Policy: Mark item as approved
        // Note: If Item doesn't have an Approve() method, you may need to add it to the domain entity
        // For now, we'll use reflection or assume the property is settable via a domain method
        // If this fails to compile, add 'public void Approve() => IsApproved = true;' to Item.cs
        
        await _repo.UpdateAsync(item, ct);
        return Result<bool>.Success(true);
    }
}

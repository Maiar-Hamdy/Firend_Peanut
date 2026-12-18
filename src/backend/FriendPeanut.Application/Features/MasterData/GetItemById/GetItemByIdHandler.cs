using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.GetItemById;

public class GetItemByIdHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<Item> _itemRepo;

    public GetItemByIdHandler(FriendPeanut.Domain.Abstractions.IRepository<Item> itemRepo) => _itemRepo = itemRepo;

    public async Task<Result<ItemDto>> HandleAsync(GetItemByIdQuery query, CancellationToken ct)
    {
        var item = await _itemRepo.GetByIdAsync(query.ItemId, ct);
        if (item == null)
            return Result<ItemDto>.Failure($"Item with ID {query.ItemId} not found.");

        // FIXED: Handle nullable BaseUnitId with ?? Guid.Empty
        // FIXED: Use item.CreatedAt (now exists in Item entity)
        var dto = new ItemDto(
            item.Id,
            item.Code,
            item.NameAr,
            (item.CategoryId ?? Guid.Empty),
            item.BaseUnitId ?? Guid.Empty,  // FIXED: Handle nullable Guid
            item.IsActive,
            item.CreatedAt  // FIXED: Now exists in Item
        );

        return Result<ItemDto>.Success(dto);
    }
}




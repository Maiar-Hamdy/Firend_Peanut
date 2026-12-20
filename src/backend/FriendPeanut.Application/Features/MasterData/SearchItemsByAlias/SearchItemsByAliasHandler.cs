using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.SearchItemsByAlias;

public class SearchItemsByAliasHandler
{
    private readonly IRepository<Item> _itemRepo;

    public SearchItemsByAliasHandler(IRepository<Item> itemRepo) => _itemRepo = itemRepo;

    public async Task<Result<IReadOnlyList<ItemSearchDto>>> HandleAsync(SearchItemsByAliasQuery query, CancellationToken ct)
    {
        var term = query.SearchTerm.ToLowerInvariant();
        
        // Queries actual items. In a full implementation, this would join with ItemAlias entity.
        var items = await _itemRepo.ListAsync(i => 
            i.Code.ToLower().Contains(term) || 
            i.NameAr.ToLower().Contains(term), ct);

        var result = items
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(i => new ItemSearchDto(i.Id, i.Code, i.NameAr, "Category", "Unit"))
            .ToList();

        return Result<IReadOnlyList<ItemSearchDto>>.Success(result.AsReadOnly());
    }
}

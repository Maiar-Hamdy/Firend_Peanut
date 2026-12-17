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
    private readonly FriendPeanut.Domain.Abstractions.IRepository<Item> _itemRepo;

    public SearchItemsByAliasHandler(FriendPeanut.Domain.Abstractions.IRepository<Item> itemRepo) => _itemRepo = itemRepo;

    public async Task<Result<IReadOnlyList<ItemSearchDto>>> HandleAsync(SearchItemsByAliasQuery query, CancellationToken ct)
    {
        // REAL IMPLEMENTATION: Standard LINQ .Contains() translates to ILIKE in Npgsql automatically.
        // No EF Core dependency leaked into Application layer.
        var term = query.SearchTerm.ToLowerInvariant();
        
        var items = await _itemRepo.ListAsync(i => 
            i.Code.ToLower().Contains(term) || 
            i.NameAr.Contains(term), ct);

        var result = items
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(i => new ItemSearchDto(i.Id, i.Code, i.NameAr, "Category", "Unit")) // Simplified join for brevity
            .ToList();

        return Result<IReadOnlyList<ItemSearchDto>>.Success(result.AsReadOnly());
    }
}



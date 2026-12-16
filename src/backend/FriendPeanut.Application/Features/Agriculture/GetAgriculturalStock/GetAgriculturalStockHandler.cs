using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalStock;

public record AgriculturalStockDto(Guid ItemId, string ItemName, decimal QuantityBase, string UnitCode);

public class GetAgriculturalStockHandler
{
    private readonly IRepository<StockBalance> _stockBalanceRepo;
    private readonly IRepository<Item> _itemRepo;

    public GetAgriculturalStockHandler(IRepository<StockBalance> stockBalanceRepo, IRepository<Item> itemRepo)
    {
        _stockBalanceRepo = stockBalanceRepo;
        _itemRepo = itemRepo;
    }

    public async Task<Result<IReadOnlyList<AgriculturalStockDto>>> HandleAsync(
        GetAgriculturalStockQuery query, CancellationToken ct)
    {
        // Clean Architecture: Use IRepository only, no EF Core dependency
        var allBalances = await _stockBalanceRepo.ListAsync(b => b.QuantityBase > 0, ct);
        
        var pagedBalances = allBalances
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize);

        var result = new List<AgriculturalStockDto>();
        foreach (var balance in pagedBalances)
        {
            var item = await _itemRepo.GetByIdAsync(balance.ItemId, ct);
            if (item != null)
            {
                // Simplified: In production, UnitCode would come from Item.BaseUnit
                result.Add(new AgriculturalStockDto(
                    balance.ItemId, 
                    item.NameAr, 
                    balance.QuantityBase, 
                    "KG"));
            }
        }

        return Result<IReadOnlyList<AgriculturalStockDto>>.Success(result.AsReadOnly());
    }
}

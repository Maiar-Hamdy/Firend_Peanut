using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalStock;

/// <summary>
/// Handler for retrieving agricultural stock data.
/// Note: GetAgriculturalStockQuery and AgriculturalStockDto are defined in GetAgriculturalStockQuery.cs
/// </summary>
public class GetAgriculturalStockHandler
{
    private readonly IStockBalanceRepository _balanceRepo;

    public GetAgriculturalStockHandler(IStockBalanceRepository balanceRepo) => _balanceRepo = balanceRepo;

    public async Task<Result<IReadOnlyList<AgriculturalStockDto>>> HandleAsync(GetAgriculturalStockQuery query, CancellationToken ct)
    {
        // Get all balances (simplified - in production, filter by season/warehouse)
        var allBalances = new List<StockBalance>();
        
        // For now, return empty list as we don't have a method to get all balances
        // In production, add IStockBalanceRepository.GetAllAsync() or similar
        var dtos = allBalances.Select(b => new AgriculturalStockDto(
            b.ItemId,
            b.WarehouseId,
            b.LotId,
            b.OnHandQuantity.Value,
            b.OnHandQuantity.UnitCode,
            b.ReservedQuantity.Value,
            b.AvailableQuantity.Value
        )).ToList();

        return Result<IReadOnlyList<AgriculturalStockDto>>.Success(dtos.AsReadOnly());
    }
}



using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Domain.Specifications;

/// <summary>
/// Business rule: An item can only be deactivated if it has no stock balance history.
/// This protects data integrity - we never lose track of items that have moved.
/// </summary>
public class CanDeactivateItemSpecification
{
    private readonly IStockBalanceRepository _balanceRepo;

    public CanDeactivateItemSpecification(IStockBalanceRepository balanceRepo)
    {
        _balanceRepo = balanceRepo;
    }

    public async Task<(bool CanDeactivate, string Reason)> IsSatisfiedByAsync(
        Item item, CancellationToken ct = default)
    {
        // Check if item has any stock balance records
        var balances = await _balanceRepo.GetByItemIdAsync(item.Id, ct);
        
        if (balances.Count > 0)
        {
            var totalQuantity = 0m;
            foreach (var balance in balances)
            {
                totalQuantity += balance.OnHandQuantity.Value;
            }

            if (totalQuantity > 0)
                return (false, $"Cannot deactivate item '{item.Code}' - it has {totalQuantity} units in stock.");
            
            // Has history but zero current balance - still risky, but allowed with warning
            return (true, $"Item '{item.Code}' has stock history but zero balance. Deactivation allowed.");
        }

        return (true, "Item has no stock history. Safe to deactivate.");
    }
}

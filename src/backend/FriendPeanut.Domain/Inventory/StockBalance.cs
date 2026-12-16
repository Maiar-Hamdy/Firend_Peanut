using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;
namespace FriendPeanut.Domain.Inventory;
public class StockBalance : AggregateRoot {
    public Guid ItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid LotId { get; private set; }
    public Guid BaseUnitId { get; private set; }
    public decimal QuantityBase { get; private set; }
    public bool NegativeOverrideAuthorized { get; private set; }
    public string? NegativeOverrideReason { get; private set; }
    private StockBalance() { }
    public StockBalance(Guid id, Guid itemId, Guid warehouseId, Guid lotId, Guid baseUnitId) : base(id) {
        ItemId = itemId; WarehouseId = warehouseId; LotId = lotId; BaseUnitId = baseUnitId; QuantityBase = 0;
    }
    public void AddQuantity(decimal amount) {
        if (amount <= 0) throw new DomainException("Amount to add must be positive.");
        QuantityBase += amount;
        Version++;
    }
    public void DeductQuantity(decimal amount, bool allowNegative = false, string? reason = null) {
        if (amount <= 0) throw new DomainException("Amount to deduct must be positive.");
        if (!allowNegative && (QuantityBase - amount) < 0)
            throw new BusinessRuleViolationException("Insufficient stock. Negative stock requires explicit override authorization.");
        if (allowNegative && (QuantityBase - amount) < 0) {
            if (string.IsNullOrWhiteSpace(reason)) throw new DomainException("Negative override requires a non-empty reason.");
            NegativeOverrideAuthorized = true;
            NegativeOverrideReason = reason;
        }
        QuantityBase -= amount;
        Version++;
    }
}

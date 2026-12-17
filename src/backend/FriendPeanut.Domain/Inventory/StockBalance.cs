using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Events;

namespace FriendPeanut.Domain.Inventory;

/// <summary>
/// Represents the current stock balance for an item in a specific warehouse and lot.
/// Raises domain events when quantity changes for audit and integration.
/// </summary>
public class StockBalance : AggregateRoot
{
    public Guid ItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? LotId { get; private set; }
    public Quantity OnHandQuantity { get; private set; } = null!;
    public Quantity ReservedQuantity { get; private set; } = null!;
    public Quantity AvailableQuantity => new Quantity(
        Math.Max(0, OnHandQuantity.Value - ReservedQuantity.Value),
        OnHandQuantity.UnitCode);

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private StockBalance() { }

    public StockBalance(Guid id, Guid itemId, Guid warehouseId, Guid? lotId, decimal initialQuantity)
        : base(id)
    {
        ItemId = itemId;
        WarehouseId = warehouseId;
        LotId = lotId;
        OnHandQuantity = new Quantity(Math.Max(0, initialQuantity), "KG");
        ReservedQuantity = new Quantity(0, "KG");
    }

    public void AddQuantity(decimal amount, Guid changedBy, string reason)
    {
        if (amount <= 0)
            throw new Common.Exceptions.DomainException("Add amount must be positive.");

        var previous = OnHandQuantity.Value;
        OnHandQuantity = new Quantity(OnHandQuantity.Value + amount, OnHandQuantity.UnitCode);
        
        _domainEvents.Add(new StockBalanceChangedEvent(
            ItemId, WarehouseId, LotId, previous, OnHandQuantity.Value, reason, changedBy));
    }

    public void DeductQuantity(decimal amount, Guid changedBy, string reason)
    {
        if (amount <= 0)
            throw new Common.Exceptions.DomainException("Deduct amount must be positive.");

        var newQuantity = OnHandQuantity.Value - amount;
        if (newQuantity < 0)
            throw new Common.Exceptions.DomainException(
                $"Cannot deduct {amount} - would result in negative balance. Current: {OnHandQuantity.Value}");

        var previous = OnHandQuantity.Value;
        OnHandQuantity = new Quantity(newQuantity, OnHandQuantity.UnitCode);
        
        _domainEvents.Add(new StockBalanceChangedEvent(
            ItemId, WarehouseId, LotId, previous, OnHandQuantity.Value, reason, changedBy));
    }

    public void ReserveQuantity(decimal amount)
    {
        if (amount <= 0)
            throw new Common.Exceptions.DomainException("Reserve amount must be positive.");

        if (AvailableQuantity.Value < amount)
            throw new Common.Exceptions.DomainException(
                $"Cannot reserve {amount} - only {AvailableQuantity.Value} available.");

        ReservedQuantity = new Quantity(ReservedQuantity.Value + amount, ReservedQuantity.UnitCode);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

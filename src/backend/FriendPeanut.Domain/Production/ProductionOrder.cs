using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Production;

public class ProductionOrder : Document
{
    public string OrderNumber { get; set; } = string.Empty;
    public Guid FactoryId { get; set; }
    public Guid WarehouseId { get; set; }
    public DateOnly OrderDate { get; set; }
    
    public virtual ICollection<ProductionInput> Inputs { get; set; } = new List<ProductionInput>();
    public virtual ICollection<ProductionOutput> Outputs { get; set; } = new List<ProductionOutput>();
    public virtual ICollection<ProductionLoss> Losses { get; set; } = new List<ProductionLoss>();
    public virtual ICollection<ProductionCost> Costs { get; set; } = new List<ProductionCost>();

    // Parameterless constructor for EF Core
    public ProductionOrder() { }

    // Constructor with parameters
    public ProductionOrder(Guid id, string orderNumber, Guid factoryId, DateOnly orderDate)
    {
        Id = id;
        OrderNumber = orderNumber;
        FactoryId = factoryId;
        OrderDate = orderDate;
        // Status is inherited from Document, will be set via MarkAsPosted()
    }

    /// <summary>
    /// Marks the production order as posted after atomic stock document creation.
    /// Uses protected setters from base Document class.
    /// </summary>
    public void MarkAsPosted()
    {
        // Status and PostedAt are inherited from Document with protected setters
        Status = DocumentStatus.Posted;
        PostedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marks the production order as completed (ready for posting).
    /// </summary>
    public void MarkAsCompleted()
    {
        Status = DocumentStatus.Completed;
    }

    /// <summary>
    /// Starts the production order.
    /// </summary>
    public void StartProduction()
    {
        Status = DocumentStatus.InProgress;
    }

    /// <summary>
    /// Cancels the production order.
    /// </summary>
    public void Cancel(string reason)
    {
        Status = DocumentStatus.Cancelled;
    }

    /// <summary>
    /// Adds an input to the production order.
    /// </summary>
    public void AddInput(Guid itemId, Guid warehouseId, Guid? lotId, decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Input quantity must be greater than zero.", nameof(quantity));
        }

        var input = new ProductionInput(Id, itemId, warehouseId, lotId, quantity);
        Inputs.Add(input);
    }

    /// <summary>
    /// Adds an output to the production order.
    /// </summary>
    public void AddOutput(Guid itemId, Guid warehouseId, Guid? lotId, decimal quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Output quantity must be greater than zero.", nameof(quantity));
        }

        var output = new ProductionOutput(Id, itemId, warehouseId, lotId, quantity);
        Outputs.Add(output);
    }

    /// <summary>
    /// Records a loss in the production order.
    /// </summary>
    public void RecordLoss(Guid itemId, decimal quantity, string reason)
    {
        if (quantity <= 0)
        {
            throw new ArgumentException("Loss quantity must be greater than zero.", nameof(quantity));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Loss reason is required.", nameof(reason));
        }

        var loss = new ProductionLoss
        {
            ProductionOrderId = Id,
            ItemId = itemId,
            Quantity = quantity,
            Reason = reason,
            RecordedAt = DateTime.UtcNow
        };
        Losses.Add(loss);
    }
    // Constructor with 6 arguments for CreateSortingOrderHandler
    public ProductionOrder(Guid id, string orderNumber, Guid factoryId, DateOnly orderDate, Guid warehouseId, string? notes)
    {
        Id = id;
        OrderNumber = orderNumber;
        FactoryId = factoryId;
        OrderDate = orderDate;
        WarehouseId = warehouseId;
        // Notes can be stored if needed
        Status = DocumentStatus.Draft;
    }


    /// <summary>
    /// Adds a production cost record to the order.
    /// </summary>
    public ProductionCost AddCost(decimal amount, string description, string costKind = "OTHER", string currency = "EGP")
    {
        if (amount <= 0)
        {
            throw new DomainException("Production cost amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Production cost description is required.");
        }

        var cost = new ProductionCost(Guid.NewGuid(), Id, costKind, new Money(amount, currency));
        Costs.Add(cost);
        return cost;
    }
}




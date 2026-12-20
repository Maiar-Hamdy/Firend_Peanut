using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory;

/// <summary>
/// INV-10: Stock Document Line with support for actual/book quantities (Stock Count)
/// </summary>
public class StockDocumentLine : Entity
{
    public Guid StockDocumentId { get; set; }
    public const string DefaultLotNumber = "DEFAULT";

    public Guid ItemId { get; set; }
    public decimal Quantity { get; set; }

    /// <summary>Lot the movement applies to (T-09); untracked items use <see cref="DefaultLotNumber"/>.</summary>
    public string LotNumber { get; set; } = DefaultLotNumber;
    
    // INV-10: For Stock Count - actual quantity counted vs book quantity expected
    public decimal? ActualQuantity { get; set; }
    public decimal? BookQuantity { get; set; }

    public StockDocumentLine() { }

    public StockDocumentLine(Guid stockDocumentId, Guid itemId, decimal quantity)
    {
        StockDocumentId = stockDocumentId;
        ItemId = itemId;
        Quantity = quantity;
    }

    public StockDocumentLine(Guid stockDocumentId, Guid itemId, decimal quantity, string lotNumber)
        : this(stockDocumentId, itemId, quantity)
    {
        LotNumber = string.IsNullOrWhiteSpace(lotNumber) ? DefaultLotNumber : lotNumber.Trim();
    }

    /// <summary>
    /// INV-10: Set count quantities for variance calculation
    /// </summary>
    public void SetCountQuantities(decimal actualQuantity, decimal bookQuantity)
    {
        ActualQuantity = actualQuantity;
        BookQuantity = bookQuantity;
    }

    /// <summary>
    /// INV-10: Calculate variance between actual and book quantities
    /// </summary>
    public decimal GetVariance()
    {
        var actual = ActualQuantity ?? Quantity;
        var book = BookQuantity ?? Quantity;
        return actual - book;
    }
}

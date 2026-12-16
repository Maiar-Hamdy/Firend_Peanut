using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Inventory;

public class StockDocumentLine : Entity
{
    public Guid StockDocumentId { get; private set; }
    public int LineNo { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LotId { get; private set; }
    public Quantity EnteredQuantity { get; private set; } = null!;
    public Quantity BaseQuantity { get; private set; } = null!;
    public short Direction { get; private set; }
    public Money? UnitPrice { get; private set; }
    public string ItemNameSnapshot { get; private set; } = null!;

    private StockDocumentLine() { }

    public StockDocumentLine(
        Guid id, Guid docId, int lineNo, Guid itemId, Guid lotId,
        Quantity entered, Quantity baseQty, short direction, string itemName) : base(id)
    {
        StockDocumentId = docId;
        LineNo = lineNo;
        ItemId = itemId;
        LotId = lotId;
        EnteredQuantity = entered ?? throw new DomainException("Entered quantity required.");
        BaseQuantity = baseQty ?? throw new DomainException("Base quantity required.");

        if (direction != 1 && direction != -1)
            throw new DomainException("Direction must be 1 (In) or -1 (Out).");

        Direction = direction;
        ItemNameSnapshot = Guard.AgainstNullOrWhiteSpace(itemName, nameof(itemName));
    }

    public void SetPrice(Money price) => UnitPrice = price;
}

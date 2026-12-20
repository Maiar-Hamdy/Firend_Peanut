using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Inventory;

public class DocumentLine : Entity
{
    public Guid DocumentId { get; private set; }
    public int LineNo { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LotId { get; private set; }
    public Quantity EnteredQuantity { get; private set; } = null!;
    public Quantity BaseQuantity { get; private set; } = null!;
    public short Direction { get; private set; }
    public Money? UnitPrice { get; private set; }
    public string ItemNameSnapshot { get; private set; } = null!;
    public string? Description { get; private set; }

    private DocumentLine() { }

    public DocumentLine(
        Guid id,
        Guid documentId,
        int lineNo,
        Guid itemId,
        Guid lotId,
        Quantity enteredQuantity,
        Quantity baseQuantity,
        short direction,
        string itemNameSnapshot) : base(id)
    {
        DocumentId = documentId;
        LineNo = lineNo;
        ItemId = itemId;
        LotId = lotId;
        EnteredQuantity = enteredQuantity ?? throw new DomainException("Entered quantity is required.");
        BaseQuantity = baseQuantity ?? throw new DomainException("Base quantity is required.");

        if (direction != 1 && direction != -1)
            throw new DomainException("Direction must be 1 (In) or -1 (Out).");

        Direction = direction;
        ItemNameSnapshot = Guard.AgainstNullOrWhiteSpace(itemNameSnapshot, nameof(itemNameSnapshot));
    }

    public void SetPrice(Money price) => UnitPrice = price;
}

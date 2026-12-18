using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;

namespace FriendPeanut.Domain.PurchasesAndSales;

public class SalesLine : Entity
{
    public Guid SalesDocumentId { get; private set; }
    public int LineNo { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LotId { get; private set; }
    public Quantity EnteredQuantity { get; private set; } = null!;
    public Money UnitPrice { get; private set; } = null!;
    public string ItemNameSnapshot { get; private set; } = null!;

    private SalesLine() { }

    public SalesLine(Guid id, Guid docId, int lineNo, Guid itemId, Guid lotId, Quantity qty, Money price, string itemName) : base(id)
    {
        SalesDocumentId = docId;
        LineNo = lineNo;
        ItemId = itemId;
        LotId = lotId;
        EnteredQuantity = qty ?? throw new Common.Exceptions.DomainException("Quantity is required.");
        UnitPrice = price ?? throw new Common.Exceptions.DomainException("Price is required.");
        ItemNameSnapshot = Guard.AgainstNullOrWhiteSpace(itemName, nameof(itemName));
    }
}

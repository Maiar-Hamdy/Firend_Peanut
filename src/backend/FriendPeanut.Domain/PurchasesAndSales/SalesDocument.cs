using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.PurchasesAndSales;

public class SalesDocument : Document
{
    public Guid PartyId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? StockDocumentId { get; private set; }

    private readonly List<SalesLine> _lines = new();
    public IReadOnlyCollection<SalesLine> Lines => _lines.AsReadOnly();

    private SalesDocument() { }

    public SalesDocument(Guid id, string documentNo, DateOnly documentDate, Guid createdBy, Guid partyId, Guid warehouseId)
        : base(id, documentNo, "SALE", documentDate, createdBy)
    {
        PartyId = partyId;
        WarehouseId = warehouseId;
    }

    public void AddLine(SalesLine line)
    {
        if (Status != DocumentStatus.Draft)
            throw new Common.Exceptions.BusinessRuleViolationException("Cannot add lines to non-Draft sales document.");
        _lines.Add(line);
    }
}

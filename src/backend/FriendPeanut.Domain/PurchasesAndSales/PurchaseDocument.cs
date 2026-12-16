using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Inventory;
namespace FriendPeanut.Domain.PurchasesAndSales;
public class PurchaseDocument : Document {
    public Guid PartyId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? StockDocumentId { get; private set; }
    private readonly List<PurchaseLine> _lines = new();
    public IReadOnlyCollection<PurchaseLine> Lines => _lines.AsReadOnly();
    private PurchaseDocument() { }
    public PurchaseDocument(Guid id, string documentNo, DateOnly documentDate, Guid createdBy, Guid partyId, Guid warehouseId) 
        : base(id, documentNo, "PURCHASE", documentDate, createdBy) {
        PartyId = partyId; WarehouseId = warehouseId;
    }
    public void AddLine(PurchaseLine line) {
        if (Status != DocumentStatus.Draft) throw new Common.Exceptions.BusinessRuleViolationException("Cannot add lines to non-Draft purchase document.");
        _lines.Add(line);
    }
}

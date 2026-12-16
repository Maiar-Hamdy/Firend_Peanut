using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Inventory;

public class StockDocument : Document
{
    public string MovementType { get; private set; } = null!;
    public Guid WarehouseId { get; private set; }
    public Guid? CounterWarehouseId { get; private set; }
    public Guid? PartyId { get; private set; }

    private readonly List<StockDocumentLine> _lines = new();
    public IReadOnlyCollection<StockDocumentLine> Lines => _lines.AsReadOnly();

    private StockDocument() { }

    public StockDocument(Guid id, string documentNo, DateOnly documentDate, Guid createdBy, string movementType, Guid warehouseId)
        : base(id, documentNo, "STOCK", documentDate, createdBy)
    {
        MovementType = Guard.AgainstNullOrWhiteSpace(movementType, nameof(movementType));
        WarehouseId = warehouseId;
    }

    public void AddLine(StockDocumentLine line)
    {
        if (Status != DocumentStatus.Draft)
            throw new BusinessRuleViolationException("Cannot add lines to non-Draft document.");
        _lines.Add(line);
    }

    public void SetTransferDestination(Guid counterWarehouseId)
    {
        if (MovementType != "TRANSFER")
            throw new BusinessRuleViolationException("Only TRANSFER documents can have a counter warehouse.");
        CounterWarehouseId = counterWarehouseId;
    }
}

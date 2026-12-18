using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Agriculture;

public class HarvestReceipt : Document
{
    public Guid AgriStageId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LotId { get; private set; }
    public decimal QuantityBase { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? StockDocumentId { get; private set; }

    private HarvestReceipt() { }

    public HarvestReceipt(
        Guid id, string documentNo, DateOnly documentDate, Guid createdBy,
        Guid agriStageId, Guid itemId, Guid lotId, decimal quantityBase, Guid warehouseId)
        : base(id, documentNo, "HARVEST", documentDate, createdBy)
    {
        AgriStageId = agriStageId;
        ItemId = itemId;
        LotId = lotId;
        QuantityBase = Guard.AgainstZeroOrNegative(quantityBase, nameof(quantityBase));
        WarehouseId = warehouseId;
    }

    public void LinkStockDocument(Guid stockDocumentId)
    {
        StockDocumentId = stockDocumentId;
    }
}

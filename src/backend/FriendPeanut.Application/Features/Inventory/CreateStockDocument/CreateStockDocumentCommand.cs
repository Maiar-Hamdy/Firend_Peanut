using System;

namespace FriendPeanut.Application.Features.Inventory.CreateStockDocument
{
    public class CreateStockDocumentCommand
    {
        public string DocumentType { get; init; } = string.Empty;
        public Guid WarehouseId { get; init; }
        public Guid CostCenterId { get; init; }
        public DateTime DocumentDate { get; init; }
        public Guid CreatedByUserId { get; init; }
    }
}

using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory;

public enum StockDocumentType { Issue, Receipt, Transfer }

public class StockDocument : AggregateRoot
{
    public StockDocumentType DocumentType { get; set; }
    public Guid ReferenceId { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public DateOnly DocumentDate { get; set; }
    public DocumentStatus Status { get; set; }
    public string DocumentNo { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public virtual ICollection<StockDocumentLine> Lines { get; set; } = new List<StockDocumentLine>();

    public StockDocument() { }

    public StockDocument(
        Guid id,
        StockDocumentType documentType,
        Guid referenceId,
        string referenceType,
        Guid warehouseId,
        DateOnly documentDate)
    {
        Id = id;
        DocumentType = documentType;
        ReferenceId = referenceId;
        ReferenceType = referenceType;
        WarehouseId = warehouseId;
        DocumentDate = documentDate;
        Status = DocumentStatus.Draft;
        DocumentNo = $"SD-{DateTime.UtcNow:yyyyMMddHHmmss}";
        CreatedAt = DateTime.UtcNow;
    }
}

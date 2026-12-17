using System;
using System.Collections.Generic;

namespace FriendPeanut.Domain.Entities
{
    public class StockDocument
    {
        public Guid Id { get; private set; }
        public string DocumentNumber { get; private set; }
        public string DocumentType { get; private set; }
        public DateTime DocumentDate { get; private set; }
        public string Status { get; private set; }
        public Guid WarehouseId { get; private set; }
        public string IdempotencyKey { get; private set; }
        public decimal Version { get; private set; }
        public List<StockDocumentLine> Lines { get; private set; } = new List<StockDocumentLine>();

        private StockDocument() { }

        public StockDocument(Guid id, string documentNumber, string documentType, DateTime documentDate, Guid warehouseId, string idempotencyKey)
        {
            Id = id;
            DocumentNumber = documentNumber;
            DocumentType = documentType;
            DocumentDate = documentDate;
            Status = "Draft";
            WarehouseId = warehouseId;
            IdempotencyKey = idempotencyKey;
            Version = 1.0m;
        }

        public void Submit() { if (Status != "Draft") throw new InvalidOperationException("Only Draft documents can be submitted."); Status = "Submitted"; }
        public void Approve() { if (Status != "Submitted") throw new InvalidOperationException("Only Submitted documents can be approved."); Status = "Approved"; }
        public void Post() { if (Status != "Approved") throw new InvalidOperationException("Only Approved documents can be posted."); Status = "Posted"; }
        public void Cancel() { if (Status == "Posted") throw new InvalidOperationException("Posted documents cannot be cancelled. Use Reversal."); Status = "Cancelled"; }
    }

    public class StockDocumentLine
    {
        public Guid Id { get; private set; }
        public Guid StockDocumentId { get; private set; }
        public Guid ItemId { get; private set; }
        public string UnitCode { get; private set; }
        public decimal Quantity { get; private set; }
        public decimal UnitCost { get; private set; }

        private StockDocumentLine() { }
        public StockDocumentLine(Guid id, Guid stockDocumentId, Guid itemId, string unitCode, decimal quantity, decimal unitCost)
        {
            Id = id; StockDocumentId = stockDocumentId; ItemId = itemId; UnitCode = unitCode; Quantity = quantity; UnitCost = unitCost;
        }
    }
}

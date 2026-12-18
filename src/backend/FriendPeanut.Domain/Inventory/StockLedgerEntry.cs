using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Domain.Inventory
{
    /// <summary>
    /// INV-02, INV-07: Append-only Stock Ledger Entry
    /// </summary>
    public class StockLedgerEntry
    {
        public Guid Id { get; private set; }
        public Guid StockDocumentId { get; private set; }
        public Guid ItemId { get; private set; }
        public Guid WarehouseId { get; private set; }
        public string LotNumber { get; private set; } = null!;
        public decimal Quantity { get; private set; }
        public decimal BalanceAfter { get; private set; }
        public decimal UnitCost { get; private set; }
        public string TransactionType { get; private set; } = null!;
        public DateTime OccurredAtUtc { get; private set; }
        public Guid? ReversesEntryId { get; private set; }
        public string ItemCodeSnapshot { get; private set; } = null!;
        public string WarehouseCodeSnapshot { get; private set; } = null!;

        private StockLedgerEntry() { }

        public StockLedgerEntry(Guid docId, Guid itemId, Guid whId, string lot, 
            decimal qty, decimal balance, string transactionType, 
            string itemCode, string whCode, Guid? reversesId = null)
        {
            if (qty == 0) throw new DomainException("كمية الحركة لا يمكن أن تكون صفراً");
            if (itemId == Guid.Empty || whId == Guid.Empty) 
                throw new DomainException("معرفات الصنف أو المخزن غير صالحة");
            
            Id = Guid.NewGuid();
            StockDocumentId = docId;
            ItemId = itemId;
            WarehouseId = whId;
            LotNumber = lot ?? "DEFAULT";
            Quantity = qty;
            BalanceAfter = balance;
            TransactionType = transactionType;
            OccurredAtUtc = DateTime.UtcNow;
            ItemCodeSnapshot = itemCode;
            WarehouseCodeSnapshot = whCode;
            ReversesEntryId = reversesId;
        }
    }
}

using System;

namespace FriendPeanut.Domain.Production
{
    public class ProductionOrderOutput
    {
        public Guid Id { get; set; }
        public Guid ProductionOrderId { get; set; }
        public Guid ItemId { get; set; }
        public Guid? LotId { get; set; }
        public decimal Quantity { get; set; }
        public string UnitCode { get; set; } = string.Empty;
        
        public virtual ProductionOrder ProductionOrder { get; set; } = null!;
    }
}

using System;

namespace FriendPeanut.Domain.Entities
{
    public class ProductionOrder
    {
        public Guid Id { get; private set; }
        public string OrderNumber { get; private set; }
        public Guid FactoryId { get; private set; }
        public Guid RunDefinitionId { get; private set; }
        public string Status { get; private set; }
        public DateTime StartDate { get; private set; }
        public DateTime? EndDate { get; private set; }

        // EF Core private constructor with nullable compliance
        private ProductionOrder() 
        { 
            OrderNumber = string.Empty; 
            Status = string.Empty; 
        }

        public ProductionOrder(Guid id, string orderNumber, Guid factoryId, Guid runDefinitionId, DateTime startDate)
        {
            Id = id; 
            OrderNumber = orderNumber; 
            FactoryId = factoryId; 
            RunDefinitionId = runDefinitionId; 
            Status = "Planned"; 
            StartDate = startDate;
        }

        public void Start() { if (Status != "Planned") throw new InvalidOperationException("Only Planned orders can be started."); Status = "InProgress"; }
        public void Complete(DateTime endDate) { if (Status != "InProgress") throw new InvalidOperationException("Only InProgress orders can be completed."); Status = "Completed"; EndDate = endDate; }
    }
}

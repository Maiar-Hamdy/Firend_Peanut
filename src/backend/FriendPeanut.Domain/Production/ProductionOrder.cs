using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Inventory;
namespace FriendPeanut.Domain.Production;
public class ProductionOrder : Document {
    public Guid FactoryId { get; private set; }
    public Guid ResponsibleUserId { get; private set; }
    public Guid? ParentOrderId { get; private set; }
    private readonly List<ProductionStage> _stages = new();
    public IReadOnlyCollection<ProductionStage> Stages => _stages.AsReadOnly();
    private ProductionOrder() { }
    public ProductionOrder(Guid id, string documentNo, DateOnly documentDate, Guid createdBy, Guid factoryId, Guid responsibleUserId) 
        : base(id, documentNo, "PRODUCTION", documentDate, createdBy) {
        FactoryId = factoryId;
        ResponsibleUserId = responsibleUserId;
    }
    public void AddStage(ProductionStage stage) {
        if (Status != DocumentStatus.Draft) throw new Common.Exceptions.BusinessRuleViolationException("Cannot modify stages of non-Draft order.");
        _stages.Add(stage);
    }
}

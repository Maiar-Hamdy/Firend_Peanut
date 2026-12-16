using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionInput : Entity
{
    public Guid StageId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LotId { get; private set; }
    public decimal QuantityBase { get; private set; }
    public Guid? SourceOutputId { get; private set; }

    private ProductionInput() { }

    public ProductionInput(Guid id, Guid stageId, Guid itemId, Guid lotId, decimal quantityBase) : base(id)
    {
        StageId = stageId;
        ItemId = itemId;
        LotId = lotId;
        QuantityBase = Guard.AgainstZeroOrNegative(quantityBase, nameof(quantityBase));
    }

    public void LinkSourceOutput(Guid sourceOutputId)
    {
        SourceOutputId = sourceOutputId;
    }
}

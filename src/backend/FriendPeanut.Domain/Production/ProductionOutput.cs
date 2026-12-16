using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionOutput : Entity
{
    public Guid StageId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LotId { get; private set; }
    public decimal QuantityBase { get; private set; }
    public string OutputKind { get; private set; } = null!;

    private ProductionOutput() { }

    public ProductionOutput(Guid id, Guid stageId, Guid itemId, Guid lotId, decimal quantityBase, string outputKind) : base(id)
    {
        StageId = stageId;
        ItemId = itemId;
        LotId = lotId;
        QuantityBase = Guard.AgainstZeroOrNegative(quantityBase, nameof(quantityBase));
        OutputKind = outputKind == "FINAL" || outputKind == "INTERMEDIATE" || outputKind == "BYPRODUCT" || outputKind == "RECOVERED"
            ? outputKind
            : throw new Common.Exceptions.DomainException("Output kind must be FINAL, INTERMEDIATE, BYPRODUCT, or RECOVERED.");
    }
}

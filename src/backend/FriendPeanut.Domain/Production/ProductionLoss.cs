using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionLoss : Entity
{
    public Guid StageId { get; private set; }
    public decimal QuantityBase { get; private set; }
    public string Reason { get; private set; } = null!;
    public Guid? ApprovedBy { get; private set; }

    private ProductionLoss() { }

    public ProductionLoss(Guid id, Guid stageId, decimal quantityBase, string reason) : base(id)
    {
        StageId = stageId;
        QuantityBase = Guard.AgainstZeroOrNegative(quantityBase, nameof(quantityBase));
        Reason = Guard.AgainstNullOrWhiteSpace(reason, nameof(reason));
    }

    public void Approve(Guid approvedBy)
    {
        ApprovedBy = approvedBy;
    }
}

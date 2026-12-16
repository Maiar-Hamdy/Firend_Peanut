using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionStage : Entity
{
    public Guid OrderId { get; private set; }
    public int SequenceNo { get; private set; }
    public string StageType { get; private set; } = null!;
    public string? NesbaPath { get; private set; }
    public string Status { get; private set; } = null!;
    public decimal InputQuantity { get; private set; }
    public decimal OutputQuantity { get; private set; }
    public decimal LossQuantity { get; private set; }

    private ProductionStage() { }

    public ProductionStage(Guid id, Guid orderId, int sequenceNo, string stageType) : base(id)
    {
        OrderId = orderId;
        SequenceNo = sequenceNo;
        StageType = Guard.AgainstNullOrWhiteSpace(stageType, nameof(stageType));
        Status = "DRAFT";
    }

    public void RecordQuantities(decimal input, decimal output, decimal loss)
    {
        InputQuantity = Guard.AgainstNegative(input, nameof(input));
        OutputQuantity = Guard.AgainstNegative(output, nameof(output));
        LossQuantity = Guard.AgainstNegative(loss, nameof(loss));
    }

    public void MarkAsPosted() => Status = "POSTED";
}

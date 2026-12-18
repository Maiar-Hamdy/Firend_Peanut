using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class EquipmentUsage : AggregateRoot
{
    public Guid EquipmentId { get; private set; }
    public Guid BayftId { get; private set; }
    public Guid StageId { get; private set; }
    public decimal Quantity { get; private set; }
    public string Unit { get; private set; } = null!;
    public DateTime UsedAtUtc { get; private set; }

    private EquipmentUsage() { }

    public EquipmentUsage(Guid id, Guid equipmentId, Guid bayftId, Guid stageId, decimal quantity, string unit, DateTime usedAt) : base(id)
    {
        if (equipmentId == Guid.Empty) throw new ArgumentException("معرف المعدة غير صالح", nameof(equipmentId));
        if (quantity <= 0) throw new ArgumentException("كمية الاستخدام يجب أن تكون أكبر من صفر", nameof(quantity));

        EquipmentId = equipmentId;
        BayftId = bayftId;
        StageId = stageId;
        Quantity = quantity;
        Unit = Guard.AgainstNullOrWhiteSpace(unit, nameof(unit));
        UsedAtUtc = usedAt;
    }
}

using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Agriculture;

public class AgriculturalRecord : AggregateRoot
{
    public Guid WorkUnitId { get; private set; }
    public string Stage { get; private set; } = null!;
    public string Season { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public string Unit { get; private set; } = null!;
    public DateTime DateUtc { get; private set; }

    private AgriculturalRecord() { }
    public AgriculturalRecord(Guid id, Guid workUnitId, string stage, string season, decimal quantity, string unit, DateTime dateUtc) : base(id)
    {
        WorkUnitId = workUnitId; Stage = stage; Season = season; Quantity = quantity; Unit = unit; DateUtc = dateUtc;
    }
}

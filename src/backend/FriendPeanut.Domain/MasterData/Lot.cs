using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public enum LotStatus { Active, Closed, Expired }

public class Lot : AggregateRoot
{
    public string LotNumber { get; set; } = string.Empty;
    public Guid ItemId { get; set; }
    public DateTime ProductionDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public LotStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class AgriculturalCost : AggregateRoot
{
    public DateOnly CostDate { get; set; }
    public decimal Amount { get; set; }
    public bool IsApproved { get; set; }
    public string Description { get; set; } = string.Empty;

    public Guid SeasonId { get; set; }
    public Guid BayftId { get; set; }
    public DateTime RecordedAt { get; set; }
}

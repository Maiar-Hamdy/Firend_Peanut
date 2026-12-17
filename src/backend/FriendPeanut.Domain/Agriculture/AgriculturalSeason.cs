using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public enum SeasonStatus { Active, Closed }

public class AgriculturalSeason : AggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public SeasonStatus Status { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

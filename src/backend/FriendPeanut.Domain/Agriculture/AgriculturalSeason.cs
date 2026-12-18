using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public enum SeasonStatus { Active, Closed }

public class AgriculturalSeason : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public SeasonStatus Status { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public bool IsClosed { get; private set; }
    public bool IsActive { get; private set; }

    private AgriculturalSeason() { }

    public AgriculturalSeason(Guid id, string name, DateTime startDate) : base(id)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        StartDate = startDate;
        Status = SeasonStatus.Active;
        IsClosed = false;
        IsActive = true;
    }

    public void Close(DateTime endDate)
    {
        if (endDate < StartDate)
            throw new ArgumentException("تاريخ الانتهاء يجب أن يكون بعد تاريخ البداية", nameof(endDate));
        
        IsClosed = true;
        Status = SeasonStatus.Closed;
        EndDate = endDate;
    }

    public void Reopen()
    {
        IsClosed = false;
        Status = SeasonStatus.Active;
        EndDate = null;
    }
}

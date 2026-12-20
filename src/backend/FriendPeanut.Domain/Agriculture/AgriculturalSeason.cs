using System;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;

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

    /// <summary>
    /// AGR-01: Validates that this season doesn't overlap with existing seasons.
    /// </summary>
    public void ValidateNoOverlap(DateTime existingStart, DateTime? existingEnd)
    {
        if (existingEnd.HasValue)
        {
            // Check if new season overlaps with existing closed season
            if (StartDate <= existingEnd.Value && (!EndDate.HasValue || EndDate.Value >= existingStart))
            {
                throw new DomainException($"Season '{Name}' overlaps with an existing season from {existingStart:yyyy-MM-dd} to {existingEnd.Value:yyyy-MM-dd}.");
            }
        }
        else
        {
            // Existing season is still active, check if new season starts before it ends
            if (StartDate <= DateTime.UtcNow)
            {
                throw new DomainException($"Cannot create season '{Name}' that starts in the past while another season is still active.");
            }
        }
    }

    public void Close(DateTime endDate)
    {
        if (endDate < StartDate)
            throw new DomainException("تاريخ الانتهاء يجب أن يكون بعد تاريخ البداية");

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

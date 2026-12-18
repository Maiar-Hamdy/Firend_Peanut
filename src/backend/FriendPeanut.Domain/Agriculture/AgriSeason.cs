using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class AgriSeason : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public DateOnly StartsOn { get; private set; }
    public DateOnly? EndsOn { get; private set; }
    public string Status { get; private set; } = null!;

    private AgriSeason() { }

    public AgriSeason(Guid id, string code, string nameAr, DateOnly startsOn) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        StartsOn = startsOn;
        Status = "PLANNED";
    }

    public void SetEndDate(DateOnly endsOn)
    {
        if (endsOn < StartsOn)
            throw new Common.Exceptions.BusinessRuleViolationException("End date must be after start date.");
        EndsOn = endsOn;
    }

    public void Activate()
    {
        if (Status != "PLANNED")
            throw new Common.Exceptions.BusinessRuleViolationException("Only PLANNED seasons can be activated.");
        Status = "ACTIVE";
    }

    public void Close()
    {
        if (Status != "ACTIVE")
            throw new Common.Exceptions.BusinessRuleViolationException("Only ACTIVE seasons can be closed.");
        Status = "CLOSED";
    }
}

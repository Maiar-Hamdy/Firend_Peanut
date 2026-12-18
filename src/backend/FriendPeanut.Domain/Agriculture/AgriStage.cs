using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class AgriStage : AggregateRoot
{
    public Guid WorkUnitId { get; private set; }
    public string NameAr { get; private set; } = null!;
    public int SequenceNo { get; private set; }
    public DateOnly? StartsOn { get; private set; }
    public DateOnly? EndsOn { get; private set; }

    private AgriStage() { }

    public AgriStage(Guid id, Guid workUnitId, string nameAr, int sequenceNo) : base(id)
    {
        WorkUnitId = workUnitId;
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        SequenceNo = sequenceNo > 0 ? sequenceNo : throw new Common.Exceptions.DomainException("Sequence number must be greater than 0.");
    }

    public void SetDates(DateOnly? startsOn, DateOnly? endsOn)
    {
        if (startsOn.HasValue && endsOn.HasValue && endsOn.Value < startsOn.Value)
            throw new Common.Exceptions.BusinessRuleViolationException("End date must be after start date.");
        StartsOn = startsOn;
        EndsOn = endsOn;
    }
}


using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class AgriWorkUnit : AggregateRoot
{
    public Guid SeasonId { get; private set; }
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public decimal AreaFeddan { get; private set; }

    private AgriWorkUnit() { }

    public AgriWorkUnit(Guid id, Guid seasonId, string code, string nameAr, decimal areaFeddan) : base(id)
    {
        SeasonId = seasonId;
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        if (areaFeddan <= 0)
            throw new FriendPeanut.Domain.Common.Exceptions.DomainException("areaFeddan must be greater than zero.");
        AreaFeddan = areaFeddan;
    }
}


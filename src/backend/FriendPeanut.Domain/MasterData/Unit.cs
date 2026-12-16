using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Unit : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string Dimension { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private Unit() { }

    public Unit(Guid id, string code, string nameAr, string dimension) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Dimension = dimension == "MASS" || dimension == "COUNT" || dimension == "VOLUME" || dimension == "LENGTH"
            ? dimension
            : throw new Common.Exceptions.DomainException("Dimension must be MASS, COUNT, VOLUME, or LENGTH.");
        IsActive = true;
    }
}

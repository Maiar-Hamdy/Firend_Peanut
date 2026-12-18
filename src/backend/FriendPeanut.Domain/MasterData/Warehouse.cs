using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Warehouse : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private Warehouse() { }

    public Warehouse(Guid id, string code, string nameAr) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        IsActive = true;
    }
}

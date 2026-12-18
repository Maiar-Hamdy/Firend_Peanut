using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Agriculture;

public class Equipment : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private Equipment() { }

    public Equipment(Guid id, string code, string nameAr) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        IsActive = true;
    }
}

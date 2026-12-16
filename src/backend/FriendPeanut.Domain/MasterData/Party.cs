using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Party : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string? Phone { get; private set; }
    public bool IsActive { get; private set; }

    private Party() { }

    public Party(Guid id, string code, string nameAr) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        IsActive = true;
    }

    public void UpdateContact(string? phone) => Phone = phone;
    public void Deactivate() => IsActive = false;
}

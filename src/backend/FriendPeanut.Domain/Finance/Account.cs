using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Enums;

namespace FriendPeanut.Domain.Finance;

public class Account : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public Guid? ParentId { get; private set; }
    public AccountType AccountType { get; private set; }
    public bool IsPostable { get; private set; }
    public bool IsActive { get; private set; }

    private Account() { }

    public Account(Guid id, string code, string nameAr, AccountType accountType, bool isPostable = false) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        AccountType = accountType;
        IsPostable = isPostable;
        IsActive = true;
    }
}

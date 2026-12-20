using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class CostCenter : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public bool IsActive { get; private set; }

    private CostCenter() { }

    public CostCenter(Guid id, string code, string name, string nameAr) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        IsActive = true;
    }

    public void Update(string name, string nameAr)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
    }

    public void Deactivate() => IsActive = false;
}

using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Category : AggregateRoot
{
    public string NameAr { get; private set; } = null!;
    public string NameEn { get; private set; } = null!;
    public Guid? ParentId { get; private set; }
    public bool IsApproved { get; private set; }
    public bool IsActive { get; private set; }

    private Category() { }

    public Category(Guid id, string nameAr, string nameEn, Guid? parentId = null) : base(id)
    {
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        NameEn = Guard.AgainstNullOrWhiteSpace(nameEn, nameof(nameEn));
        ParentId = parentId;
        IsApproved = false;
        IsActive = true;
    }

    public void UpdateName(string nameAr, string nameEn)
    {
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        NameEn = Guard.AgainstNullOrWhiteSpace(nameEn, nameof(nameEn));
    }

    public void Approve() => IsApproved = true;
    public void Deactivate() => IsActive = false;
}

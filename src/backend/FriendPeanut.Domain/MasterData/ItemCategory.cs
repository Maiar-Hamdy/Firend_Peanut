using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class ItemCategory : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public Guid? ParentId { get; private set; }
    public bool IsActive { get; private set; }

    private ItemCategory() { }

    public ItemCategory(Guid id, string code, string nameAr, Guid? parentId = null) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        ParentId = parentId;
        IsActive = true;
    }
}

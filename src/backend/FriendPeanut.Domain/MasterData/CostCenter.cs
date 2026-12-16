using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class CostCenter : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public Guid? ParentId { get; private set; }
    public bool IsActive { get; private set; }

    private CostCenter() { }

    public CostCenter(Guid id, string code, string nameAr, Guid? parentId = null) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        ParentId = parentId;
        IsActive = true;
    }
}

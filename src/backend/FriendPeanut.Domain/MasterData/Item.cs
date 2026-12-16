using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Item : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string NormalizedName { get; private set; } = null!;
    public Guid CategoryId { get; private set; }
    public Guid? BaseUnitId { get; private set; }
    public bool LotTrackingEnabled { get; private set; }
    public bool IsActive { get; private set; }

    private readonly List<string> _aliases = new();
    public IReadOnlyCollection<string> Aliases => _aliases.AsReadOnly();

    private Item() { }

    public Item(Guid id, string code, string nameAr, Guid categoryId) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        NormalizedName = nameAr.Trim().ToLowerInvariant();
        CategoryId = categoryId;
        LotTrackingEnabled = true;
        IsActive = true;
    }

    public void UpdateName(string newNameAr)
    {
        NameAr = Guard.AgainstNullOrWhiteSpace(newNameAr, nameof(newNameAr));
        NormalizedName = newNameAr.Trim().ToLowerInvariant();
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}

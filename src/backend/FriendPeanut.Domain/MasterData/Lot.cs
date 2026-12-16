using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public class Lot : AggregateRoot
{
    public Guid ItemId { get; private set; }
    public string Code { get; private set; } = null!;
    public bool IsSystemUntracked { get; private set; }
    public DateOnly? ReceivedDate { get; private set; }

    private Lot() { }

    public Lot(Guid id, Guid itemId, string code) : base(id)
    {
        ItemId = itemId;
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        IsSystemUntracked = false;
    }

    public static Lot CreateSystemUntracked(Guid itemId) =>
        new(Guid.NewGuid(), itemId, "SYSTEM_UNTRACKED") { IsSystemUntracked = true };
}

namespace FriendPeanut.Domain.Common;
public abstract class Entity {
    public Guid Id { get; protected set; }
    public long Version { get; protected set; } = 1;
    protected Entity() { }
    protected Entity(Guid id) => Id = id;
}


using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Identity;

public class UserResourceScope : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid ResourceId { get; private set; }
    public string ResourceType { get; private set; } = null!;

    private UserResourceScope() { }
    public UserResourceScope(Guid id, Guid userId, Guid resourceId, string resourceType) : base(id)
    {
        UserId = userId; ResourceId = resourceId; ResourceType = resourceType;
    }
}

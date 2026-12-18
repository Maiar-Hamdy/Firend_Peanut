using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Identity;

/// <summary>
/// Represents the many-to-many relationship between AppUser and Role.
/// Maps to the user_roles table in 001_schema.sql.
/// </summary>
public class UserRole : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }

    // Navigation properties (optional, for EF Core)
    public AppUser? User { get; private set; }
    public Role? Role { get; private set; }

    private UserRole() { }

    /// <summary>
    /// Full constructor with Id.
    /// </summary>
    public UserRole(Guid id, Guid userId, Guid roleId) : base(id)
    {
        UserId = userId;
        RoleId = roleId;
    }

    /// <summary>
    /// Constructor without Id (auto-generated) - required by Emad's EfIdentityStores.cs.
    /// </summary>
    public UserRole(Guid userId, Guid roleId) : base(Guid.NewGuid())
    {
        UserId = userId;
        RoleId = roleId;
    }
}

using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Identity;

/// <summary>
/// Represents the many-to-many relationship between Role and Permission.
/// Maps to the role_permissions table in 001_schema.sql.
/// Required by Emad's IdentityPlatformConfigurations.cs.
/// </summary>
public class RolePermission : AggregateRoot
{
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }

    // Navigation properties (optional, for EF Core)
    public Role? Role { get; private set; }
    public Permission? Permission { get; private set; }

    private RolePermission() { }

    public RolePermission(Guid id, Guid roleId, Guid permissionId) : base(id)
    {
        RoleId = roleId;
        PermissionId = permissionId;
    }
}

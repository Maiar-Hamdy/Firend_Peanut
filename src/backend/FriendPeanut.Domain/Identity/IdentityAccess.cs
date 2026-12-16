namespace FriendPeanut.Domain.Identity;

/// <summary>Role (AUTH-04/05; DATA §3 <c>roles</c>). Codes are the profile names from BACKEND §5.</summary>
public sealed class Role
{
    private Role()
    {
    }

    public Role(Guid id, string code, string name)
    {
        Id = id;
        Code = code;
        Name = name;
    }

    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;
}

/// <summary>Named permission, <c>resource.action</c> convention (API §4).</summary>
public sealed class Permission
{
    private Permission()
    {
    }

    public Permission(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;
}

public sealed class UserRole
{
    private UserRole()
    {
    }

    public UserRole(Guid userId, Guid roleId)
    {
        UserId = userId;
        RoleId = roleId;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }
}

public sealed class RolePermission
{
    private RolePermission()
    {
    }

    public RolePermission(Guid roleId, Guid permissionId)
    {
        RoleId = roleId;
        PermissionId = permissionId;
    }

    public Guid RoleId { get; private set; }

    public Guid PermissionId { get; private set; }
}

/// <summary>Resource dimensions a grant can scope (API §3 bootstrap scopes).</summary>
public enum ResourceDimension
{
    Warehouse,
    Factory,
    FinanceAccount,
}

/// <summary>
/// One scoped grant (AUTH-05; DATA §3 <c>resource_grants</c>): subject
/// (user or role), dimension + resource id, permission name. **Empty scope
/// grants nothing** — there is no empty=all convention.
/// </summary>
public sealed class ResourceGrant
{
    private ResourceGrant()
    {
    }

    public ResourceGrant(
        Guid id,
        Guid? userId,
        Guid? roleId,
        ResourceDimension dimension,
        Guid resourceId,
        string permissionName,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId)
    {
        if ((userId is null) == (roleId is null))
        {
            throw new ArgumentException("Exactly one of userId/roleId must be set.");
        }

        Id = id;
        UserId = userId;
        RoleId = roleId;
        Dimension = dimension;
        ResourceId = resourceId;
        PermissionName = permissionName;
        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = createdByUserId;
    }

    public Guid Id { get; private set; }

    public Guid? UserId { get; private set; }

    public Guid? RoleId { get; private set; }

    public ResourceDimension Dimension { get; private set; }

    public Guid ResourceId { get; private set; }

    public string PermissionName { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid CreatedByUserId { get; private set; }
}

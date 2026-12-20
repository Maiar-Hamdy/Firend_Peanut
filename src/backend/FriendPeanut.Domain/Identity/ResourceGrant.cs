using System;
using System.Collections.Generic;

namespace FriendPeanut.Domain.Identity;

public record ResourceGrant
{
    public Guid Id { get; init; }
    public Guid? ResourceId { get; init; }
    public IReadOnlyList<Guid> ResourceIds { get; init; }
    public Guid? RoleId { get; init; }
    public ResourceDimension Dimension { get; init; }
    public Guid PermissionId { get; init; }
    public string PermissionName { get; init; } = string.Empty;
    public string? Scope { get; init; }
    public DateTimeOffset GrantedAt { get; init; }
    public Guid GrantedBy { get; init; }
    public Guid? UserId { get; init; }
    
    /// <summary>
    /// Alias for GrantedAt. Has a private setter for EF Core compatibility.
    /// </summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }
    
    /// <summary>
    /// Alias for GrantedBy. Has a private setter for EF Core compatibility.
    /// </summary>
    public Guid CreatedByUserId { get; private set; }

    /// <summary>
    /// Creates a grant for either a user subject or a role subject. The
    /// permission is identified by its stable name; the surrogate permission
    /// id is resolved by the persistence layer when required.
    /// </summary>
    public ResourceGrant(
        Guid id,
        Guid? userId,
        Guid? roleId,
        ResourceDimension dimension,
        Guid resourceId,
        string permissionName,
        DateTimeOffset grantedAt,
        Guid grantedBy)
    {
        Id = id;
        UserId = userId;
        RoleId = roleId;
        Dimension = dimension;
        ResourceId = resourceId;
        ResourceIds = new List<Guid> { resourceId }.AsReadOnly();
        PermissionName = permissionName;
        PermissionId = Guid.Empty;
        Scope = null;
        GrantedAt = grantedAt;
        GrantedBy = grantedBy;

        // Aliases persisted for EF Core compatibility with the data model.
        CreatedAtUtc = grantedAt;
        CreatedByUserId = grantedBy;
    }

    public ResourceGrant() 
    {
        ResourceIds = new List<Guid>().AsReadOnly();
    }
}

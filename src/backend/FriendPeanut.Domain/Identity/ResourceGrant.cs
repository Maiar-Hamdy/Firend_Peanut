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

    public ResourceGrant(
        Guid id,
        Guid? resourceId,
        Guid? roleId,
        ResourceDimension dimension,
        Guid permissionId,
        string? scope,
        DateTimeOffset grantedAt,
        Guid grantedBy)
    {
        Id = id;
        ResourceId = resourceId;
        ResourceIds = resourceId.HasValue 
            ? new List<Guid> { resourceId.Value }.AsReadOnly() 
            : new List<Guid>().AsReadOnly();
        RoleId = roleId;
        Dimension = dimension;
        PermissionId = permissionId;
        Scope = scope;
        GrantedAt = grantedAt;
        GrantedBy = grantedBy;
        UserId = grantedBy;
        PermissionName = string.Empty;
        
        // Initialize aliases for EF Core
        CreatedAtUtc = grantedAt;
        CreatedByUserId = grantedBy;
    }

    public ResourceGrant() 
    {
        ResourceIds = new List<Guid>().AsReadOnly();
    }
}

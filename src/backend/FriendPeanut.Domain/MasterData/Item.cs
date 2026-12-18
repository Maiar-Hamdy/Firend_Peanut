using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

public enum ItemStatus { Active, Inactive, Deactivated }

public class Item : AggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public Guid? BaseUnitId { get; set; }
    public bool IsApproved { get; set; }
    public bool IsActive { get; set; } = true;
    public ItemStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeactivatedAt { get; set; }
    public string? DeactivatedBy { get; set; }
    public string? DeactivationReason { get; set; }

    public Item() { }

    public Item(Guid id, string name, string code)
    {
        Id = id;
        Name = name;
        NameAr = name;
        Code = code;
        IsApproved = false;
        IsActive = true;
        Status = ItemStatus.Active;
        CreatedAt = DateTime.UtcNow;
    }

    public Item(Guid id, string name, string code, Guid? categoryId)
    {
        Id = id;
        Name = name;
        NameAr = name;
        Code = code;
        CategoryId = categoryId;
        IsApproved = false;
        IsActive = true;
        Status = ItemStatus.Active;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>Deactivates the item (soft delete).</summary>
    public void Deactivate()
    {
        IsActive = false;
        Status = ItemStatus.Deactivated;
        DeactivatedAt = DateTime.UtcNow;
    }

    /// <summary>Deactivates the item with reason and user info.</summary>
    public void Deactivate(string reason, string userId)
    {
        IsActive = false;
        Status = ItemStatus.Deactivated;
        DeactivatedAt = DateTime.UtcNow;
        DeactivatedBy = userId;
        DeactivationReason = reason;
    }

    /// <summary>Deactivates the item with reason, user, and timestamp.</summary>
    public void Deactivate(string reason, string userId, DateTime deactivatedAt)
    {
        IsActive = false;
        Status = ItemStatus.Deactivated;
        DeactivatedAt = deactivatedAt;
        DeactivatedBy = userId;
        DeactivationReason = reason;
    }

    public void Activate()
    {
        IsActive = true;
        Status = ItemStatus.Active;
    }
    public void Retire() => IsActive = false;
    public void Update(string name, string nameAr, string baseUnit) { Name = name; NameAr = nameAr; }
    public void Approve()
    {
        IsApproved = true;
        Status = ItemStatus.Active;
    }
}



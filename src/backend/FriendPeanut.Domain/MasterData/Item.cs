using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

/// <summary>
/// Represents an item in the master catalog.
/// </summary>
public class Item : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string? NormalizedName { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid? BaseUnitId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool LotTrackingEnabled { get; private set; } = false;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public Guid? DeactivatedBy { get; private set; }
    public string? DeactivationReason { get; private set; }
    public DateTime? DeactivatedAt { get; private set; }

    private Item() { }

    /// <summary>
    /// Minimal constructor (backward compatible with existing code).
    /// </summary>
    public Item(Guid id, string code, string nameAr, Guid categoryId) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        NormalizedName = nameAr.Trim().ToLowerInvariant();
        CategoryId = categoryId;
        CreatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Full constructor with all parameters.
    /// </summary>
    public Item(Guid id, string code, string nameAr, Guid categoryId, Guid? baseUnitId = null, bool lotTrackingEnabled = false) 
        : this(id, code, nameAr, categoryId)
    {
        BaseUnitId = baseUnitId;
        LotTrackingEnabled = lotTrackingEnabled;
    }

    /// <summary>
    /// Updates the item's core properties.
    /// </summary>
    public void Update(string code, string nameAr, Guid categoryId, Guid changedBy)
    {
        if (!IsActive)
            throw new Common.Exceptions.DomainException($"Cannot update deactivated item '{Code}'.");
        
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        NormalizedName = nameAr.Trim().ToLowerInvariant();
        CategoryId = categoryId;
    }

    /// <summary>
    /// Deactivates the item with audit information.
    /// </summary>
    public void Deactivate(Guid deactivatedBy, string reason)
    {
        if (!IsActive)
            throw new Common.Exceptions.DomainException($"Item '{Code}' is already deactivated.");
        
        IsActive = false;
        DeactivatedBy = deactivatedBy;
        DeactivationReason = Guard.AgainstNullOrWhiteSpace(reason, nameof(reason));
        DeactivatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Backward-compatible single-parameter Deactivate.
    /// </summary>
    public void Deactivate(Guid deactivatedBy) => Deactivate(deactivatedBy, "No reason provided");

    public void Activate()
    {
        IsActive = true;
        DeactivatedBy = null;
        DeactivationReason = null;
        DeactivatedAt = null;
    }
}

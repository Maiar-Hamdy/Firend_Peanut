using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance.Advanced;

// FIN-10: Observed register. NO automatic depreciation engine.
public class AssetRegister : AggregateRoot
{
    public string AssetTag { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public decimal AcquisitionCost { get; private set; }
    public DateTime AcquisitionDateUtc { get; private set; }
    public bool IsActive { get; private set; }

    private AssetRegister() { }

    public AssetRegister(Guid id, string assetTag, string description, decimal cost, DateTime dateUtc) : base(id)
    {
        AssetTag = Guard.AgainstNullOrWhiteSpace(assetTag, nameof(assetTag));
        Description = Guard.AgainstNullOrWhiteSpace(description, nameof(description));
        if (cost < 0) throw new DomainException("Acquisition cost cannot be negative.");
        AcquisitionCost = cost;
        AcquisitionDateUtc = dateUtc;
        IsActive = true;
    }

    public void DisposeAsset() => IsActive = false;
}

// FIN-11: Partner capital movements
public class PartnerCapitalMovement : AggregateRoot
{
    public Guid PartyId { get; private set; }
    public decimal Amount { get; private set; }
    public string MovementType { get; private set; } = null!; // "Contribution", "Withdrawal"
    public DateTime MovementDateUtc { get; private set; }
    public string? EvidenceReference { get; private set; }

    private PartnerCapitalMovement() { }

    public PartnerCapitalMovement(Guid id, Guid partyId, decimal amount, string type, DateTime dateUtc, string? evidence) : base(id)
    {
        if (amount <= 0) throw new DomainException("Movement amount must be positive.");
        PartyId = partyId;
        Amount = amount;
        MovementType = Guard.AgainstNullOrWhiteSpace(type, nameof(type));
        MovementDateUtc = dateUtc;
        EvidenceReference = evidence;
    }
}

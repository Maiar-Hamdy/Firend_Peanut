using System;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Domain.Production;

/// <summary>
/// CAT-06: Versioned Run Definition for consistent master data.
/// </summary>
public class RunDefinition : AggregateRoot
{
    public string FactoryType { get; private set; } = string.Empty;
    public Guid InputItemId { get; private set; }
    public Guid OutputItemId { get; private set; }
    public Guid? WasteItemId { get; private set; }
    public decimal StandardYieldPercentage { get; private set; }

    private RunDefinition() { }

    public RunDefinition(
        Guid id,
        string factoryType,
        Guid inputItemId,
        Guid outputItemId,
        Guid? wasteItemId,
        decimal standardYieldPercentage) : base(id)
    {
        FactoryType = Guard.AgainstNullOrWhiteSpace(factoryType, nameof(factoryType));
        InputItemId = inputItemId;
        OutputItemId = outputItemId;
        WasteItemId = wasteItemId;
        StandardYieldPercentage = standardYieldPercentage;
    }

    /// <summary>
    /// CAT-06: Bumps the version when the run definition is updated.
    /// Uses the inherited Version property from Entity base class.
    /// </summary>
    public void BumpVersion() 
    { 
        Version++; 
    }
}

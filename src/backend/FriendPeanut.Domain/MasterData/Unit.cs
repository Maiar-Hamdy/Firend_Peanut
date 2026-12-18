using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.MasterData;

/// <summary>
/// Represents a unit of measurement (KG, TON, PCS, etc.).
/// Supports conversion between units of the same dimension via BaseConversionFactor.
/// </summary>
public class Unit : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    
    /// <summary>
    /// The dimension this unit belongs to (MASS, VOLUME, COUNT, LENGTH, AREA).
    /// Used to prevent invalid conversions between different dimensions.
    /// </summary>
    public string Dimension { get; private set; } = "MASS";
    
    /// <summary>
    /// Conversion factor to the base unit of this dimension.
    /// Example: KG = 1, TON = 1000, GRAM = 0.001
    /// For COUNT dimension, always 1.
    /// </summary>
    public decimal BaseConversionFactor { get; private set; } = 1m;
    
    public bool IsActive { get; private set; } = true;

    private Unit() { }

    /// <summary>
    /// Full constructor with all parameters including conversion factor.
    /// </summary>
    public Unit(Guid id, string code, string nameAr, string dimension, decimal baseConversionFactor = 1m) 
        : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Dimension = Guard.AgainstNullOrWhiteSpace(dimension, nameof(dimension)).ToUpperInvariant();
        BaseConversionFactor = baseConversionFactor > 0 ? baseConversionFactor : 1m;
    }

    /// <summary>
    /// Backward-compatible constructor (without conversion factor, defaults to 1).
    /// </summary>
    public Unit(Guid id, string code, string nameAr, string dimension) 
        : this(id, code, nameAr, dimension, 1m) { }

    /// <summary>
    /// Minimal backward-compatible constructor (3 params, dimension defaults to MASS).
    /// </summary>
    public Unit(Guid id, string code, string nameAr) 
        : this(id, code, nameAr, "MASS", 1m) { }

    public void Update(string code, string nameAr, string dimension, decimal baseConversionFactor)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Dimension = Guard.AgainstNullOrWhiteSpace(dimension, nameof(dimension)).ToUpperInvariant();
        BaseConversionFactor = baseConversionFactor > 0 ? baseConversionFactor : 1m;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}

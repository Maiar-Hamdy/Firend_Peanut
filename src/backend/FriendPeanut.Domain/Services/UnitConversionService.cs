using System;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Domain.Services;

/// <summary>
/// Domain service for converting quantities between units of the same dimension.
/// Uses BaseConversionFactor to pivot through the base unit of each dimension.
/// </summary>
public class UnitConversionService
{
    /// <summary>
    /// Converts a quantity from one unit to another.
    /// Formula: targetQuantity = (sourceQuantity * sourceFactor) / targetFactor
    /// </summary>
    public Quantity Convert(Quantity source, Unit sourceUnit, Unit targetUnit)
    {
        if (sourceUnit == null) throw new DomainException("Source unit cannot be null.");
        if (targetUnit == null) throw new DomainException("Target unit cannot be null.");

        // Validate same dimension
        if (!string.Equals(sourceUnit.Dimension, targetUnit.Dimension, StringComparison.OrdinalIgnoreCase))
            throw new DomainException(
                $"Cannot convert between different dimensions: {sourceUnit.Dimension} and {targetUnit.Dimension}");

        // Same unit - no conversion needed
        if (sourceUnit.Id == targetUnit.Id || sourceUnit.Code == targetUnit.Code)
            return source;

        // Get conversion factors with safety fallback
        var sourceFactor = GetSafeConversionFactor(sourceUnit);
        var targetFactor = GetSafeConversionFactor(targetUnit);

        if (targetFactor == 0)
            throw new DomainException($"Target unit '{targetUnit.Code}' has invalid conversion factor (zero).");

        // Convert: source -> base unit -> target unit
        var baseQuantity = source.Value * sourceFactor;
        var targetQuantity = baseQuantity / targetFactor;

        return new Quantity(Math.Round(targetQuantity, 6), targetUnit.Code);
    }

    /// <summary>
    /// Converts a quantity to the base unit of its dimension.
    /// </summary>
    public Quantity ConvertToBase(Quantity source, Unit sourceUnit)
    {
        if (sourceUnit == null) throw new DomainException("Source unit cannot be null.");

        var sourceFactor = GetSafeConversionFactor(sourceUnit);
        var baseQuantity = source.Value * sourceFactor;

        return new Quantity(Math.Round(baseQuantity, 6), $"BASE_{sourceUnit.Dimension}");
    }

    /// <summary>
    /// Gets the conversion factor between two units (for display purposes).
    /// </summary>
    public decimal GetConversionFactor(Unit sourceUnit, Unit targetUnit)
    {
        if (sourceUnit == null || targetUnit == null) return 1m;
        
        var sourceFactor = GetSafeConversionFactor(sourceUnit);
        var targetFactor = GetSafeConversionFactor(targetUnit);
        
        if (targetFactor == 0) return 0m;
        
        return sourceFactor / targetFactor;
    }

    /// <summary>
    /// Safely gets the conversion factor, defaulting to 1 if invalid.
    /// </summary>
    private static decimal GetSafeConversionFactor(Unit unit)
    {
        var factorProperty = unit.GetType().GetProperty("BaseConversionFactor");
        if (factorProperty != null)
        {
            var value = factorProperty.GetValue(unit);
            if (value is decimal decimalValue && decimalValue > 0)
                return decimalValue;
        }
        
        return 1m;
    }
}

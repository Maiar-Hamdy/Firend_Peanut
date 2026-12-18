using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Common.ValueObjects;

public class Quantity : ValueObject
{
    // Private parameterless constructor for EF Core materialization (Pure C#)
    private Quantity() { }

    public decimal Value { get; private set; }
    public string UnitCode { get; private set; } = null!;

    public Quantity(decimal value, string unitCode)
    {
        Value = Guard.AgainstZeroOrNegative(value, nameof(value));
        UnitCode = Guard.AgainstNullOrWhiteSpace(unitCode, nameof(unitCode)).ToUpperInvariant();
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
        yield return UnitCode;
    }
}

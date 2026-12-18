using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Common.ValueObjects;

public class Money : ValueObject
{
    // Private parameterless constructor for EF Core materialization (Pure C#)
    private Money() { }

    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!;

    public Money(decimal amount, string currency = "EGP")
    {
        Amount = Guard.AgainstNegative(amount, nameof(amount));
        Currency = Guard.AgainstNullOrWhiteSpace(currency, nameof(currency));
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }
}

using System;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Domain.Finance;

public class Currency
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsBaseCurrency { get; private set; }
    public decimal ConversionRateToBase { get; private set; }
    public DateTime RateEffectiveDateUtc { get; private set; }

    private Currency() { }

    public Currency(string code, string name, bool isBaseCurrency, decimal conversionRateToBase)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 3) throw new DomainException("Currency code must be exactly 3 characters.");
        if (conversionRateToBase <= 0) throw new DomainException("Conversion rate must be greater than zero.");

        Id = Guid.NewGuid();
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        IsBaseCurrency = isBaseCurrency;
        ConversionRateToBase = conversionRateToBase;
        RateEffectiveDateUtc = DateTime.UtcNow;
    }

    public void UpdateRate(decimal newRate)
    {
        if (newRate <= 0) throw new DomainException("Conversion rate must be greater than zero.");
        ConversionRateToBase = newRate;
        RateEffectiveDateUtc = DateTime.UtcNow;
    }
}

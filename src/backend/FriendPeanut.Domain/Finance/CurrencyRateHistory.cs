using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance;

/// <summary>
/// Immutable history of currency rate changes for audit and snapshot purposes.
/// </summary>
public class CurrencyRateHistory : AggregateRoot
{
    public Guid CurrencyId { get; private set; }
    public decimal Rate { get; private set; }
    public DateTime EffectiveFromUtc { get; private set; }
    public DateTime? EffectiveToUtc { get; private set; }
    public bool IsApproved { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTime? ApprovedAtUtc { get; private set; }

    private CurrencyRateHistory() { }

    public CurrencyRateHistory(
        Guid id,
        Guid currencyId,
        decimal rate,
        DateTime effectiveFromUtc) : base(id)
    {
        if (rate <= 0) throw new DomainException("Currency rate must be positive.");
        CurrencyId = currencyId;
        Rate = rate;
        EffectiveFromUtc = effectiveFromUtc;
        IsApproved = false;
    }

    public void Approve(string approvedBy, DateTime approvedAtUtc)
    {
        if (IsApproved) throw new DomainException("Rate already approved.");
        IsApproved = true;
        ApprovedBy = approvedBy;
        ApprovedAtUtc = approvedAtUtc;
    }
}

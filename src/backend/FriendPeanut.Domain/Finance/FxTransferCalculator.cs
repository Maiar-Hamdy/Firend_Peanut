using System;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Finance;

public sealed record FxCalculationResult(
    decimal BaseAmount,
    decimal SettlementBaseAmount,
    decimal RealizedGainOrLoss);

/// <summary>
/// FIN-05: Calculates base-currency amounts and realized FX gain/loss using dual-currency clearing rules.
/// </summary>
public static class FxTransferCalculator
{
    public static FxCalculationResult Calculate(
        decimal foreignAmount,
        decimal bookingSpotRate,
        decimal settlementSpotRate,
        int roundingDigits = 2)
    {
        if (foreignAmount <= 0)
            throw new DomainException("Foreign amount must be greater than zero.");
        if (bookingSpotRate <= 0)
            throw new DomainException("Booking spot rate must be greater than zero.");
        if (settlementSpotRate <= 0)
            throw new DomainException("Settlement spot rate must be greater than zero.");

        var baseAmount = Math.Round(foreignAmount * bookingSpotRate, roundingDigits, MidpointRounding.AwayFromZero);
        var settlementBaseAmount = Math.Round(foreignAmount * settlementSpotRate, roundingDigits, MidpointRounding.AwayFromZero);
        var realizedGainOrLoss = settlementBaseAmount - baseAmount;

        return new FxCalculationResult(baseAmount, settlementBaseAmount, realizedGainOrLoss);
    }
}

using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;
using System;

namespace FriendPeanut.Domain.Finance;

/// <summary>
/// Records the financial impact of a posted document.
/// This is a simplified version; the actual ledger update will integrate with Yara's kernel.
/// </summary>
public class BalanceEffect : AggregateRoot
{
    public Guid SourceDocumentId { get; private set; }
    public string SourceDocumentType { get; private set; } = null!;
    public Guid AccountId { get; private set; }
    public decimal Amount { get; private set; }
    public string EffectType { get; private set; } = null!; // "Debit" or "Credit"
    public DateTime EffectiveDateUtc { get; private set; }

    private BalanceEffect() { }

    public BalanceEffect(
        Guid id,
        Guid sourceDocumentId,
        string sourceDocumentType,
        Guid accountId,
        decimal amount,
        string effectType,
        DateTime effectiveDateUtc) : base(id)
    {
        if (amount <= 0) throw new DomainException("Balance effect amount must be positive.");
        SourceDocumentId = sourceDocumentId;
        SourceDocumentType = sourceDocumentType;
        AccountId = accountId;
        Amount = amount;
        EffectType = effectType;
        EffectiveDateUtc = effectiveDateUtc;
    }
}

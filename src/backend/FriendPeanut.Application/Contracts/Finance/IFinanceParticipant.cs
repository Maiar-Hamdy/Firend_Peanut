using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Contracts.Finance;

/// <summary>
/// TRD-07 / INV-02: Finance Participant Port
/// Allows the stock/trade posting kernel to atomically create financial journals.
/// Implemented by Infrastructure to ensure trade-stock-finance commit as one unit.
/// </summary>
public interface IFinanceParticipant
{
    Task PostTradeJournalAsync(
        Guid tradeDocumentId,
        Guid partyId,
        decimal totalAmount,
        string currencyCode,
        CancellationToken ct);
}

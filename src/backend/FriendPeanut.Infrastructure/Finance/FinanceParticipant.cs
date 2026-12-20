using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Contracts.Finance;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Infrastructure.Finance;

/// <summary>
/// Real implementation of IFinanceParticipant.
/// In a full implementation, this would call PostJournalHandler or directly create JournalEntries.
/// For now, it logs the intent and can be configured to throw for testing atomic rollback.
/// </summary>
public class FinanceParticipant : IFinanceParticipant
{
    private readonly ILogger<FinanceParticipant> _logger;
    private readonly bool _simulateFailure;

    public FinanceParticipant(ILogger<FinanceParticipant> logger, bool simulateFailure = false)
    {
        _logger = logger;
        _simulateFailure = simulateFailure;
    }

    public async Task PostTradeJournalAsync(Guid tradeDocumentId, Guid partyId, decimal totalAmount, string currencyCode, CancellationToken ct)
    {
        if (_simulateFailure)
        {
            _logger.LogWarning("Simulated finance failure for trade document {TradeDocumentId}", tradeDocumentId);
            throw new InvalidOperationException("Simulated finance participant failure for atomic rollback testing.");
        }

        _logger.LogInformation("Posting finance journal for Trade {TradeDocumentId}, Party {PartyId}, Amount {Amount} {Currency}", 
            tradeDocumentId, partyId, totalAmount, currencyCode);

        // TODO: Integrate with Mayar's PostJournalHandler or JournalEntry repository here
        // await _journalRepo.CreateTradeJournalAsync(tradeDocumentId, partyId, totalAmount, currencyCode, ct);
        
        await Task.CompletedTask;
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Contracts.Platform;

/// <summary>
/// CONTRACT-003: Outbox Event Publisher Interface
/// Handoff to: Emad (Platform)
/// 
/// Purpose:
/// - Reliable event publishing after stock mutations
/// - Events are persisted in outbox table within the same transaction
/// - Background worker publishes to message broker
/// - Guarantees at-least-once delivery
/// </summary>
public interface IOutboxEventPublisher
{
    /// <summary>
    /// Publishes an event to the outbox (within current transaction).
    /// </summary>
    Task PublishAsync<TEvent>(
        TEvent @event,
        string eventType,
        CancellationToken ct) where TEvent : class;
}

/// <summary>
/// Event: Stock document posted
/// </summary>
public record StockDocumentPostedEvent(
    string DocumentId,
    string DocumentNumber,
    string DocumentType,
    string WarehouseId,
    string PostedByUserId,
    string PostedAtUtc,
    int LineCount,
    string TotalQuantity  // Decimal as string
);

/// <summary>
/// Event: Stock document reversed
/// </summary>
public record StockDocumentReversedEvent(
    string DocumentId,
    string DocumentNumber,
    string ReversedByUserId,
    string Reason,
    string ReversedAtUtc
);
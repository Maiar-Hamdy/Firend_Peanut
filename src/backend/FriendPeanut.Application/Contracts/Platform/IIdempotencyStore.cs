using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Contracts.Platform;

/// <summary>
/// CONTRACT-004: Idempotency Store Interface
/// Handoff to: Emad (Platform)
/// 
/// Purpose:
/// - Ensures each mutation is processed exactly once
/// - Same key + same payload = same cached result
/// - Same key + different payload = 409 Conflict
/// - Per Team Guide §04 mutation safety rules
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Gets cached result for an idempotency key.
    /// Returns null if key not found (first attempt).
    /// </summary>
    Task<IdempotencyRecord?> GetAsync(
        string idempotencyKey,
        CancellationToken ct);
    
    /// <summary>
    /// Stores result for an idempotency key.
    /// </summary>
    Task SetAsync(
        string idempotencyKey,
        string operationType,
        string resultPayload,
        TimeSpan ttl,
        CancellationToken ct);
}

/// <summary>
/// Cached idempotency record
/// </summary>
public record IdempotencyRecord(
    string IdempotencyKey,
    string OperationType,
    string ResultPayload,
    string CreatedAtUtc,
    string ExpiresAtUtc
);
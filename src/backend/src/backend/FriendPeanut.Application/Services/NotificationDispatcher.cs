using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Reports;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Application.Services;

public interface INotificationDispatcher
{
    Task DispatchAsync(string ruleName, Guid resourceId, decimal currentValue, Guid recipientId, CancellationToken ct);
}

public class NotificationDispatcher : INotificationDispatcher
{
    private readonly IApplicationDbContext _context;
    public NotificationDispatcher(IApplicationDbContext context) { _context = context; }

    public async Task DispatchAsync(string ruleName, Guid resourceId, decimal currentValue, Guid recipientId, CancellationToken ct)
    {
        var threshold = await _context.NotificationThresholds.FirstOrDefaultAsync(t => t.RuleName == ruleName && t.IsActive, ct)
            ?? throw new InvalidOperationException($"Notification rule '{ruleName}' is not configured.");

        if (currentValue < threshold.ThresholdValue) return;

        // REP-06 Acceptance: Trigger deduplication and flood prevention.
        var cutoffTime = DateTime.UtcNow.AddMinutes(-threshold.FloodPreventionWindowMinutes);
        var recent = await _context.NotificationLogs.FirstOrDefaultAsync(l => l.RuleName == ruleName && l.ResourceId == resourceId && l.RecipientId == recipientId && l.CreatedAtUtc >= cutoffTime, ct);
        if (recent != null) return; // Flood prevention: Suppress duplicate alert

        _context.NotificationLogs.Add(new NotificationLog(Guid.NewGuid(), ruleName, resourceId, recipientId, currentValue));
        await _context.SaveChangesAsync(ct);
        // TODO: Integrate with Emad's actual notification delivery infrastructure (e.g., SignalR)
    }
}

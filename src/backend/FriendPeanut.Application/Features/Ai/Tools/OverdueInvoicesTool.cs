using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class OverdueInvoicesTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "overdue_invoices";
    public OverdueInvoicesTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var asOf = AiToolArgs.GetDateTime(args, "asOfUtc", "asOf", "date") ?? DateTime.UtcNow;
        var take = Math.Clamp(AiToolArgs.GetInt(args, 20, "take", "limit"), 1, 200);
        var rows = await _store.GetOverdueInvoicesAsync(asOf, take, ct);
        return AiToolJson.Ok(ToolName, new { asOfUtc = asOf, count = rows.Count, items = rows, note = "Overdue means posted sales invoice with outstanding balance and document date before asOfUtc." });
    }
}

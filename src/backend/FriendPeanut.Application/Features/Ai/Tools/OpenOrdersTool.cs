using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class OpenOrdersTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "open_orders";
    public OpenOrdersTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var take = Math.Clamp(AiToolArgs.GetInt(args, 20, "take", "limit"), 1, 200);
        var rows = await _store.GetOpenOrdersAsync(take, ct);
        return AiToolJson.Ok(ToolName, new { count = rows.Count, items = rows, note = "Open orders are trade documents with Draft/Submitted/Approved status (not Posted/Cancelled)." });
    }
}

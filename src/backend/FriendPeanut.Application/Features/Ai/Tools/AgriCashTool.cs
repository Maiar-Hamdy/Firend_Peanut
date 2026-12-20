using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class AgriCashTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "agri_cash";
    public AgriCashTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var from = AiToolArgs.GetDateTime(args, "fromUtc", "from", "start");
        var to = AiToolArgs.GetDateTime(args, "toUtc", "to", "end");
        var row = await _store.GetAgriCashAsync(from, to, ct);
        return AiToolJson.Ok(ToolName, row);
    }
}

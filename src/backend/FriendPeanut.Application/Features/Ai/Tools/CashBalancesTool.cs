using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class CashBalancesTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "cash_balances";
    public CashBalancesTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var agriculturalOnly = AiToolArgs.GetBool(args, "agriculturalOnly", "agricultural_only", "isAgricultural");
        var rows = await _store.GetCashBalancesAsync(agriculturalOnly, ct);
        return AiToolJson.Ok(ToolName, new { count = rows.Count, items = rows, note = "Posted total is derived from approved journal lines for the account's ledger account. If no ledger postings exist, total is 0." });
    }
}

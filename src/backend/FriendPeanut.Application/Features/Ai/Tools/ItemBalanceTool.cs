using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class ItemBalanceTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "item_balance";
    public ItemBalanceTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var itemId = AiToolArgs.GetGuid(args, "itemId", "item_id", "id");
        if (!itemId.HasValue)
            return AiToolJson.Error("invalid_parameters", "itemId is required.", new { tool = ToolName, required = new[] { "itemId" } });

        var warehouseId = AiToolArgs.GetGuid(args, "warehouseId", "warehouse_id");
        var row = await _store.GetItemBalanceAsync(itemId.Value, warehouseId, ct);
        if (row is null)
            return AiToolJson.Error("not_found", "Item balance not found.", new { tool = ToolName, itemId, warehouseId });
        return AiToolJson.Ok(ToolName, row);
    }
}

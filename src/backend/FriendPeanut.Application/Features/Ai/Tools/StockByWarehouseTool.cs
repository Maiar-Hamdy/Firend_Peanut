using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class StockByWarehouseTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "stock_by_warehouse";
    public StockByWarehouseTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var warehouseId = AiToolArgs.GetGuid(args, "warehouseId", "warehouse_id", "id");
        var rows = await _store.GetStockByWarehouseAsync(warehouseId, ct);
        return AiToolJson.Ok(ToolName, new { warehouseId, count = rows.Count, items = rows });
    }
}

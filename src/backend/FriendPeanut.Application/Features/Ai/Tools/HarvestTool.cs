using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class HarvestTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "harvest";
    public HarvestTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var seasonId = AiToolArgs.GetGuid(args, "seasonId", "season_id", "agriculturalSeasonId");
        if (seasonId.HasValue)
        {
            return AiToolJson.Unavailable(ToolName,
                "Cannot filter harvest by seasonId because AgriculturalRecord has no seasonId foreign key (only Season string). Provide no seasonId to get aggregated totals by season.",
                new { seasonId });
        }

        var row = await _store.GetHarvestSummaryAsync(null, ct);
        return AiToolJson.Ok(ToolName, new
        {
            row.RecordCount,
            row.TotalQuantity,
            bySeason = row.BySeason,
            note = "Aggregated from AgriculturalRecord.Quantity grouped by Season+Unit."
        });
    }
}

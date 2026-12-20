using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

/// <summary>Legacy name kept for compatibility; real tool is GetPartySummaryTool below.</summary>
public interface IAiTool
{
    string Name { get; }
    string Description { get; }
    Task<string> ExecuteAsync(string parametersJson, string requestingUserId, CancellationToken ct);
}

public interface IPartySummaryPort
{
    Task<string> GetSummaryAsync(string parametersJson, string requestingUserId, CancellationToken ct);
}

public class GetPartySummaryTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    private readonly IAiAuthorization _authorization;
    public string ToolName => "get_party_summary";

    public GetPartySummaryTool(IAiReadStore store, IAiAuthorization authorization)
    {
        _store = store;
        _authorization = authorization;
    }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty)
            return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });

        if (!await _authorization.CanUseAiAsync(currentUserId, ct))
            return AiToolJson.Error("forbidden", "Caller lacks required permission.", new { tool = ToolName, permission = "ai.use" });

        var args = AiToolArgs.Parse(parametersJson);
        var partyCode = AiToolArgs.GetString(args, "partyCode", "code", "party_code");
        partyCode ??= AiToolArgs.ExtractPartyCode(parametersJson);
        if (string.IsNullOrWhiteSpace(partyCode))
            return AiToolJson.Error("invalid_parameters", "partyCode is required.", new { tool = ToolName, required = new[] { "partyCode" } });

        var summary = await _store.GetPartySummaryByCodeAsync(partyCode.Trim(), ct);
        if (summary is null)
            return AiToolJson.Error("not_found", "Party not found.", new { tool = ToolName, partyCode });

        return AiToolJson.Ok(ToolName, summary);
    }
}

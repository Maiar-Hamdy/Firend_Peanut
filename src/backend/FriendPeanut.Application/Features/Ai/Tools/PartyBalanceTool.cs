using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Ai.Tools;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class PartyBalanceTool : IAiReadTool
{
    private readonly IAiReadStore _store;
    public string ToolName => "party_balance";
    public PartyBalanceTool(IAiReadStore store) { _store = store; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        if (currentUserId == Guid.Empty) return AiToolJson.Error("unauthorized", "Authenticated user id is required.", new { tool = ToolName });
        var args = AiToolArgs.Parse(parametersJson);
        var partyCode = AiToolArgs.GetString(args, "partyCode", "code", "party_code") ?? AiToolArgs.ExtractPartyCode(parametersJson);
        if (string.IsNullOrWhiteSpace(partyCode))
            return AiToolJson.Error("invalid_parameters", "partyCode is required.", new { tool = ToolName, required = new[] { "partyCode" } });

        var summary = await _store.GetPartySummaryByCodeAsync(partyCode.Trim(), ct);
        if (summary is null)
            return AiToolJson.Error("not_found", "Party not found.", new { tool = ToolName, partyCode });

        return AiToolJson.Ok(ToolName, new
        {
            partyId = summary.PartyId,
            partyCode = summary.Code,
            partyName = summary.Name,
            partyNameAr = summary.NameAr,
            balance = summary.Balance,
            currency = summary.Currency,
            creditLimit = summary.CreditLimit,
            isActive = summary.IsActive
        });
    }
}

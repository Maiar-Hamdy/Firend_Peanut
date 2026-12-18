using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Ai.Tools;

public interface IAiTool
{
    string Name { get; }
    string Description { get; }
    Task<string> ExecuteAsync(string parametersJson, string requestingUserId, CancellationToken ct);
}

public class GetPartySummaryTool : IAiTool
{
    private readonly IPartySummaryPort _port;
    public string Name => "get_party_summary";
    public string Description => "Retrieves basic summary information for a party by code.";

    public GetPartySummaryTool(IPartySummaryPort port) { _port = port; }

    public async Task<string> ExecuteAsync(string parametersJson, string requestingUserId, CancellationToken ct)
    {
        return await _port.GetSummaryAsync(parametersJson, requestingUserId, ct);
    }
}

public interface IPartySummaryPort
{
    Task<string> GetSummaryAsync(string parametersJson, string requestingUserId, CancellationToken ct);
}

public class StubPartySummaryPort : IPartySummaryPort
{
    public Task<string> GetSummaryAsync(string parametersJson, string requestingUserId, CancellationToken ct)
    {
        return Task.FromResult($"{{\"status\": \"success\", \"message\": \"Stub: Party summary for user {requestingUserId}\"}}");
    }
}

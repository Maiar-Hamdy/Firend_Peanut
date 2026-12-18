using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Ai.Tools;

public interface IAiReadTool
{
    string ToolName { get; }
    Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct);
}

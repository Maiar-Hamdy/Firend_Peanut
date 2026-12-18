using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Exceptions;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Application.Features.Ai.Tools;

public interface IAiReadTool
{
    string ToolName { get; }
    Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct);
}

public class SalesSummaryTool : IAiReadTool
{
    private readonly IApplicationDbContext _context;
    public string ToolName => "sales_summary";

    public SalesSummaryTool(IApplicationDbContext context) { _context = context; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        // AI-01 Acceptance: Validate bounded parameters, no arbitrary SQL.
        // AI-01 Acceptance: Enforce current user/resource scope.
        var isAuthorized = await _context.UserResourceScopes.AnyAsync(s => s.UserId == currentUserId, ct); // Simplified scope check
        if (!isAuthorized) return JsonSerializer.Serialize(new { error = "Access denied to this resource." });

        // TODO: Inject specific read-only DbContext property for sales_summary and return bounded JSON.
        return await Task.FromResult(JsonSerializer.Serialize(new { status = "pending_implementation", tool = ToolName }));
    }
}

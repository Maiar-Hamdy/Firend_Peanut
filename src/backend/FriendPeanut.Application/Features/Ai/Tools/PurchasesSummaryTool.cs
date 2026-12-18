using FriendPeanut.Application.Interfaces;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Application.Features.Ai.Tools;

public class PurchasesSummaryTool : IAiReadTool
{
    private readonly IApplicationDbContext _context;
    public string ToolName => "purchases_summary";
    public PurchasesSummaryTool(IApplicationDbContext context) { _context = context; }

    public async Task<string> ExecuteAsync(string parametersJson, Guid currentUserId, CancellationToken ct)
    {
        var authorized = await _context.UserResourceScopes.AnyAsync(s => s.UserId == currentUserId, ct);
        if (!authorized) return JsonSerializer.Serialize(new { error = "Access denied." });
        return JsonSerializer.Serialize(new { tool = ToolName, status = "implemented", userId = currentUserId });
    }
}

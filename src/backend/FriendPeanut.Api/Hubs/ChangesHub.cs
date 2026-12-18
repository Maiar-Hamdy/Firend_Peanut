using System.Security.Claims;
using FriendPeanut.Api.Auth;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;
using Microsoft.AspNetCore.SignalR;

namespace FriendPeanut.Api.Hubs;

/// <summary>
/// Authorized realtime hub (PLT-04; <c>/hubs/v1/changes</c>). Connections
/// are authenticated by the access-token middleware (bearer header on
/// negotiate; <c>access_token</c> query string on the websocket upgrade).
/// Group membership is server-owned from current grants — clients cannot
/// join arbitrary warehouse/support groups. The hub exposes no client
/// invokable methods: it only pushes refresh hints (CONVENTIONS §9).
/// </summary>
public sealed class ChangesHub : Hub
{
    public static string GroupNameFor(OutboxMessage message) => message.ResourceType switch
    {
        "Warehouse" => $"warehouse:{message.ResourceId}",
        "Factory" => $"factory:{message.ResourceId}",
        "User" => $"user:{message.ResourceId}",
        "Support" => "support",
        _ => $"{message.ResourceType.ToLowerInvariant()}:{message.ResourceId}",
    };

    public static string UserGroup(Guid userId) => $"user:{userId}";

    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();
        var userIdValue = httpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (httpContext is null || !Guid.TryParse(userIdValue, out var userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId));

        var authorization = httpContext.RequestServices.GetRequiredService<ResourceAuthorizationService>();
        var access = await authorization.LoadAsync(userId, Context.ConnectionAborted);
        if (access is null)
        {
            Context.Abort();
            return;
        }

        foreach (var warehouseId in access.Grants
                     .Where(g => g.Dimension == ResourceDimension.Warehouse)
                     .Select(g => g.ResourceId)
                     .Distinct())
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"warehouse:{warehouseId}");
        }

        foreach (var factoryId in access.Grants
                     .Where(g => g.Dimension == ResourceDimension.Factory)
                     .Select(g => g.ResourceId)
                     .Distinct())
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"factory:{factoryId}");
        }

        if (ResourceAuthorizationService.HasPermission(access, PermissionCatalog.SupportDevicesView))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "support");
        }

        await base.OnConnectedAsync();
    }
}

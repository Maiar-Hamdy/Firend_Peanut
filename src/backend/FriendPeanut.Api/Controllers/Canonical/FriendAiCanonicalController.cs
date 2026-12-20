using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Authorization;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("friend-ai")]
[Route("api/v1/friend-ai")]
[Authorize]
[Authorize(Policy = PermissionCatalog.AiUse)]
public sealed class FriendAiCanonicalController : ControllerBase
{
    private readonly StartAiConversationHandler _start;
    private readonly GetConversationHandler _get;
    private readonly AddMessageToConversationHandler _add;
    private readonly IAiToolDispatcher _dispatcher;

    public FriendAiCanonicalController(
        StartAiConversationHandler start,
        GetConversationHandler get,
        AddMessageToConversationHandler add,
        IAiToolDispatcher dispatcher)
    {
        _start = start;
        _get = get;
        _add = add;
        _dispatcher = dispatcher;
    }

    public sealed record StartConversationRequest(string InitialPrompt);
    public sealed record AddMessageRequest(string Content);
    public sealed record ExecuteToolRequest(JsonElement? Parameters);

    [HttpPost("conversations")]
    [ProducesResponseType(typeof(AiConversationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> StartConversationAsync([FromBody] StartConversationRequest request, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            var result = await _start.HandleAsync(new StartAiConversationCommand(userId, request?.InitialPrompt ?? string.Empty), ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("conversations/{id:guid}")]
    [ProducesResponseType(typeof(AiConversationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetConversationAsync([FromRoute] Guid id, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            var result = await _get.HandleAsync(new GetAiConversationQuery(id, userId), ct);
            if (result is null) return NotFound();
            return Ok(result);
        }
        catch (DomainException ex) when (ex.Message.Contains("Access denied", StringComparison.OrdinalIgnoreCase))
        {
            return Problem(detail: "Conversation not found.", statusCode: StatusCodes.Status404NotFound);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("conversations/{id:guid}/messages")]
    [ProducesResponseType(typeof(AiConversationDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMessagesAsync([FromRoute] Guid id, CancellationToken ct)
    {
        return await GetConversationAsync(id, ct);
    }

    [HttpPost("conversations/{id:guid}/messages")]
    [ProducesResponseType(typeof(AiMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AddMessageAsync([FromRoute] Guid id, [FromBody] AddMessageRequest request, CancellationToken ct)
    {
        try
        {
            var userId = GetUserId();
            var result = await _add.HandleAsync(new AddAiMessageCommand(id, userId, request?.Content ?? string.Empty), ct);
            return Ok(result);
        }
        catch (DomainException ex) when (ex.Message.Contains("Access denied", StringComparison.OrdinalIgnoreCase))
        {
            return Problem(detail: "Conversation not found.", statusCode: StatusCodes.Status404NotFound);
        }
        catch (DomainException ex) when (ex.Message.Contains("Conversation not found", StringComparison.OrdinalIgnoreCase))
        {
            return Problem(detail: "Conversation not found.", statusCode: StatusCodes.Status404NotFound);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("tools/{toolName}/execute")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExecuteToolAsync([FromRoute] string toolName, [FromBody] ExecuteToolRequest? request, CancellationToken ct)
    {
        var userId = GetUserIdOrEmpty();
        var parametersJson = request?.Parameters is { ValueKind: not JsonValueKind.Undefined and not JsonValueKind.Null }
            ? request.Parameters.Value.GetRawText()
            : "{}";

        var json = await _dispatcher.ExecuteAsync(toolName, parametersJson, userId, ct);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement.Clone();

        if (root.TryGetProperty("status", out var statusEl) && statusEl.ValueKind == JsonValueKind.String)
        {
            var status = statusEl.GetString();
            if (string.Equals(status, "error", StringComparison.OrdinalIgnoreCase)
                && root.TryGetProperty("code", out var codeEl)
                && codeEl.ValueKind == JsonValueKind.String
                && string.Equals(codeEl.GetString(), "forbidden", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(StatusCodes.Status403Forbidden, root);
            }
        }

        return Ok(root);
    }

    private Guid GetUserId()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(userIdStr, out var userId))
            throw new DomainException("Unauthorized: Invalid User ID in authentication token.");
        return userId;
    }

    private Guid GetUserIdOrEmpty()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdStr, out var userId) ? userId : Guid.Empty;
    }
}

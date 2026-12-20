using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Policy = PermissionCatalog.AiUse)]
public class FriendAiController : ControllerBase
{
    private readonly StartAiConversationHandler _handler;

    public FriendAiController(StartAiConversationHandler handler)
    {
        _handler = handler;
    }

    [HttpPost("conversations")]
    [ProducesResponseType(typeof(AiConversationDto), 201)]
    public async Task<IActionResult> StartConversationAsync([FromBody] StartAiConversationCommand command, CancellationToken ct)
    {
        try 
        {
            // AI-04: Derive user ID from authenticated principal, NOT request body
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdStr, out var userId))
                throw new DomainException("Unauthorized: Invalid User ID in authentication token.");
            
            command = command with { UserId = userId };
            var result = await _handler.HandleAsync(command, ct);
            return StatusCode(201, result);
        } 
        catch (DomainException ex) 
        { 
            return Problem(detail: ex.Message, statusCode: 400); 
        }
    }
}

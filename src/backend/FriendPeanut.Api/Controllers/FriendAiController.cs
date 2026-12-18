using FriendPeanut.Application.Features.Ai;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class FriendAiController : ControllerBase
{
    private readonly StartAiConversationHandler _handler;
    public FriendAiController(StartAiConversationHandler handler) { _handler = handler; }

    [HttpPost("conversations")]
    [ProducesResponseType(typeof(ConversationDto), 201)]
    public async Task<IActionResult> StartConversationAsync([FromBody] StartConversationCommand cmd, CancellationToken ct)
    {
        var result = await _handler.HandleAsync(cmd, ct);
        return CreatedAtAction(nameof(GetConversation), new { id = result.Id }, result);
    }

    [HttpGet("conversations/{id:guid}")]
    public IActionResult GetConversation(Guid id) => Ok(new { id, message = "Conversation retrieval pending." });
}

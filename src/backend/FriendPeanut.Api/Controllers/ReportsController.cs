using FriendPeanut.Application.Features.Reports;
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
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly RequestExportHandler _handler;

    public ReportsController(RequestExportHandler handler)
    {
        _handler = handler;
    }

    [HttpPost("export")]
    [ProducesResponseType(typeof(ExportJobDto), 202)]
    public async Task<IActionResult> RequestExportAsync([FromBody] RequestExportCommand command, CancellationToken ct)
    {
        try 
        {
            // REP-07: Derive user ID from authenticated principal for re-authorization later
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdStr, out var userId))
                throw new DomainException("Unauthorized: Invalid User ID in authentication token.");
            
            command = command with { UserId = userId };
            var result = await _handler.HandleAsync(command, ct);
            return Accepted(result);
        } 
        catch (DomainException ex) 
        { 
            return Problem(detail: ex.Message, statusCode: 400); 
        }
    }
}

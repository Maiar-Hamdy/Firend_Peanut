using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class AgricultureController : ControllerBase
{
    private readonly ReceiveHarvestHandler _receiveHarvestHandler;

    public AgricultureController(ReceiveHarvestHandler receiveHarvestHandler)
    {
        _receiveHarvestHandler = receiveHarvestHandler;
    }

    [HttpPost("harvest/receive")]
    [Authorize(Policy = "agriculture.harvest.receive")]
    public async Task<IActionResult> ReceiveHarvest([FromBody] ReceiveHarvestCommand command, CancellationToken ct)
    {
        var result = await _receiveHarvestHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}

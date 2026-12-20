using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Policy = PermissionCatalog.TradeApprove)]
public class SettlementsController : ControllerBase
{
    private readonly AllocateSettlementHandler _handler;

    public SettlementsController(AllocateSettlementHandler handler) { _handler = handler; }

    [HttpPost("allocate")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> AllocateAsync([FromBody] AllocateSettlementCommand cmd, CancellationToken ct)
    {
        try
        {
            await _handler.HandleAsync(cmd, ct);
            return NoContent();
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:settlement-validation");
        }
    }
}

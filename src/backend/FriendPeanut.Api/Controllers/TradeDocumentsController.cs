using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class TradeDocumentsController : ControllerBase
{
    private readonly CreateTradeDocumentHandler _handler;

    public TradeDocumentsController(CreateTradeDocumentHandler handler) { _handler = handler; }

    [HttpPost]
    [ProducesResponseType(typeof(TradeDocumentDto), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateTradeDocumentCommand cmd, CancellationToken ct)
    {
        try
        {
            var result = await _handler.HandleAsync(cmd, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:trade-validation");
        }
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id) => Ok(new { id, message = "Trade query pending." });
}

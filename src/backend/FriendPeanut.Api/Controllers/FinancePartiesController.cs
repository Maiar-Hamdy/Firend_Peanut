using FriendPeanut.Application.Features.Finance.Parties;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/finance/[controller]")]
public class FinancePartiesController : ControllerBase
{
    private readonly CreatePartyHandler _createHandler;

    public FinancePartiesController(CreatePartyHandler createHandler)
    {
        _createHandler = createHandler ?? throw new ArgumentNullException(nameof(createHandler));
    }

    [HttpPost]
    [ProducesResponseType(typeof(PartyDto), 201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> CreateAsync([FromBody] CreatePartyCommand command, CancellationToken ct)
    {
        try
        {
            var result = await _createHandler.HandleAsync(command, ct);
            // Fix: Use StatusCode with 201 instead of CreatedAtAction to avoid routing issues
            return StatusCode(201, result);
        }
        catch (DomainException ex)
        {
            var statusCode = ex.Message.Contains("already exists") ? 409 : 400;
            return Problem(detail: ex.Message, statusCode: statusCode, type: "urn:friendpeanut:problem:domain-rule");
        }
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetByIdAsync(Guid id)
    {
        return Ok(new { id, message = "Party retrieval query to be implemented." });
    }
}

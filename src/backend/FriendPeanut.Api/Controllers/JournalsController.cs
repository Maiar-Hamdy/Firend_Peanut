using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class JournalsController : ControllerBase
{
    private readonly CreateJournalHandler _handler;

    public JournalsController(CreateJournalHandler handler)
    {
        _handler = handler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(JournalDto), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateJournalCommand command, CancellationToken ct)
    {
        try
        {
            var result = await _handler.HandleAsync(command, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:journal-validation");
        }
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id) => Ok(new { id, message = "Journal query to be implemented." });
}

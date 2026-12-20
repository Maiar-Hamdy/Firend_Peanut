using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Policy = PermissionCatalog.FinancePost)]
public class JournalsController : ControllerBase
{
    private readonly CreateJournalHandler _createHandler;
    private readonly ApproveJournalHandler _approveHandler;
    private readonly PostJournalHandler _postHandler;
    private readonly ReverseJournalHandler _reverseHandler;

    public JournalsController(CreateJournalHandler createHandler, ApproveJournalHandler approveHandler, PostJournalHandler postHandler, ReverseJournalHandler reverseHandler)
    {
        _createHandler = createHandler;
        _approveHandler = approveHandler;
        _postHandler = postHandler;
        _reverseHandler = reverseHandler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(JournalDto), 201)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateJournalCommand command, CancellationToken ct)
    {
        try {
            var headerKey = Request.Headers["Idempotency-Key"].ToString();
            if (!string.IsNullOrWhiteSpace(headerKey))
            {
                command = command with { IdempotencyKey = headerKey };
            }
            var result = await _createHandler.HandleAsync(command, ct);
            Response.Headers["Idempotency-Key"] = command.IdempotencyKey ?? string.Empty;
            return StatusCode(201, result);
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken ct)
    {
        try { await _approveHandler.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/post")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> PostAsync(Guid id, CancellationToken ct)
    {
        try { await _postHandler.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/reverse")]
    [ProducesResponseType(typeof(JournalDto), 201)]
    public async Task<IActionResult> ReverseAsync(Guid id, CancellationToken ct)
    {
        try {
            var result = await _reverseHandler.HandleAsync(id, ct);
            return StatusCode(201, result);
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }
}

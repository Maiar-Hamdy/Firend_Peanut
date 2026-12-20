using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Finance.CashDocuments;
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
public class CashDocumentsController : ControllerBase
{
    private readonly CreateCashDocumentHandler _createHandler;
    private readonly ApproveCashDocumentHandler _approveHandler;
    private readonly PostCashDocumentHandler _postHandler;
    private readonly CancelCashDocumentHandler _cancelHandler;

    public CashDocumentsController(
        CreateCashDocumentHandler createHandler,
        ApproveCashDocumentHandler approveHandler,
        PostCashDocumentHandler postHandler,
        CancelCashDocumentHandler cancelHandler)
    {
        _createHandler = createHandler;
        _approveHandler = approveHandler;
        _postHandler = postHandler;
        _cancelHandler = cancelHandler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(CashDocumentDto), 201)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateCashDocumentCommand command, CancellationToken ct)
    {
        try
        {
            var headerKey = Request.Headers["Idempotency-Key"].ToString();
            if (!string.IsNullOrWhiteSpace(headerKey))
            {
                command = command with { IdempotencyKey = headerKey };
            }
            var result = await _createHandler.HandleAsync(command, ct);
            Response.Headers["Idempotency-Key"] = command.IdempotencyKey ?? string.Empty;
            return StatusCode(201, result);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:cash-validation");
        }
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken ct)
    {
        try
        {
            await _approveHandler.HandleAsync(id, ct);
            return NoContent();
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:cash-lifecycle");
        }
    }

    [HttpPost("{id:guid}/post")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> PostAsync(Guid id, CancellationToken ct)
    {
        try
        {
            await _postHandler.HandleAsync(id, ct);
            return NoContent();
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:cash-lifecycle");
        }
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> CancelAsync(Guid id, CancellationToken ct)
    {
        try
        {
            await _cancelHandler.HandleAsync(id, ct);
            return NoContent();
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:cash-lifecycle");
        }
    }
}

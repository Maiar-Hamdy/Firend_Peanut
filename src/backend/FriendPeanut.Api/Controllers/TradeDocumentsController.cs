using FriendPeanut.Application.Authorization;
﻿using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Policy = PermissionCatalog.TradeApprove)]
public class TradeDocumentsController : ControllerBase
{
    private readonly CreateTradeDocumentHandler _createHandler;
    private readonly AddTradeLineHandler _addLineHandler;
    private readonly ApproveTradeDocumentHandler _approveHandler;
    private readonly PostTradeDocumentHandler _postHandler;
    private readonly ProcessTradeReturnHandler _returnHandler;

    public TradeDocumentsController(
        CreateTradeDocumentHandler createHandler,
        AddTradeLineHandler addLineHandler,
        ApproveTradeDocumentHandler approveHandler,
        PostTradeDocumentHandler postHandler,
        ProcessTradeReturnHandler returnHandler)
    {
        _createHandler = createHandler;
        _addLineHandler = addLineHandler;
        _approveHandler = approveHandler;
        _postHandler = postHandler;
        _returnHandler = returnHandler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TradeDocumentDto), 201)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateTradeDocumentCommand command, CancellationToken ct)
    {
        try {
            var result = await _createHandler.HandleAsync(command, ct);
            return StatusCode(201, result);
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/lines")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> AddLineAsync(Guid id, [FromBody] AddTradeLineCommand command, CancellationToken ct)
    {
        try {
            command = command with { TradeDocumentId = id };
            await _addLineHandler.HandleAsync(command, ct);
            return NoContent();
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ApproveAsync(Guid id, CancellationToken ct)
    {
        try {
            await _approveHandler.HandleAsync(new ApproveTradeDocumentCommand(id), ct);
            return NoContent();
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/post")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> PostAsync(Guid id, CancellationToken ct)
    {
        try {
            await _postHandler.HandleAsync(id, ct);
            return NoContent();
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/return")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ProcessReturnAsync(Guid id, [FromBody] ProcessTradeReturnCommand command, CancellationToken ct)
    {
        try {
            command = command with { OriginalTradeDocumentId = id };
            await _returnHandler.HandleAsync(command, ct);
            return NoContent();
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }
}

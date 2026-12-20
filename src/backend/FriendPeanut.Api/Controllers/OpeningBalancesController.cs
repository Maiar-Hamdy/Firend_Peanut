using FriendPeanut.Application.Authorization;
﻿using FriendPeanut.Application.Features.Finance.OpeningBalances;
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
public class OpeningBalancesController : ControllerBase
{
    private readonly ReviewOpeningBalanceHandler _reviewHandler;
    private readonly ApproveOpeningBalanceHandler _approveHandler;
    private readonly PostOpeningBalanceHandler _postHandler;

    public OpeningBalancesController(
        ReviewOpeningBalanceHandler reviewHandler,
        ApproveOpeningBalanceHandler approveHandler,
        PostOpeningBalanceHandler postHandler)
    {
        _reviewHandler = reviewHandler;
        _approveHandler = approveHandler;
        _postHandler = postHandler;
    }

    [HttpPost("{id:guid}/review")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ReviewAsync(Guid id, [FromQuery] string reviewedBy, CancellationToken ct)
    {
        try { await _reviewHandler.HandleAsync(id, reviewedBy, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ApproveAsync(Guid id, [FromQuery] string approvedBy, CancellationToken ct)
    {
        try { await _approveHandler.HandleAsync(id, approvedBy, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }

    [HttpPost("{id:guid}/post")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> PostAsync(Guid id, CancellationToken ct)
    {
        try { await _postHandler.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }
}

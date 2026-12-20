using FriendPeanut.Application.Authorization;
﻿using FriendPeanut.Application.Features.Finance.Accounts;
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
public class AccountsController : ControllerBase
{
    private readonly CreateAccountHandler _handler;
    public AccountsController(CreateAccountHandler handler) { _handler = handler; }

    [HttpPost]
    [ProducesResponseType(typeof(AccountDto), 201)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateAccountCommand cmd, CancellationToken ct)
    {
        try {
            var result = await _handler.HandleAsync(cmd, ct);
            return StatusCode(201, result);
        } catch (DomainException ex) { return Problem(detail: ex.Message, statusCode: 400); }
    }
}

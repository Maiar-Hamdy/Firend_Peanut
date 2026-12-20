using FriendPeanut.Application.Authorization;
﻿using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FriendPeanut.Application.Features.Inventory.CreateStockCount;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize(Policy = PermissionCatalog.StockView)]
public class StockCountController : ControllerBase
{
    private readonly CreateStockCountHandler _createHandler;

    public StockCountController(CreateStockCountHandler createHandler)
    {
        _createHandler = createHandler;
    }

    [HttpPost]
    [Authorize(Policy = "stock.count.create")]
    public async Task<IActionResult> CreateStockCount([FromBody] CreateStockCountCommand command, CancellationToken ct)
    {
        var result = await _createHandler.HandleAsync(command, ct);
        if (result.IsSuccess)
            return CreatedAtAction(nameof(GetStockCount), new { id = result.Value }, result.Value);
        
        return BadRequest(result.Error);
    }

    [HttpGet("{id}")]
    public IActionResult GetStockCount(Guid id)
    {
        return Ok(new { Id = id, Status = "Draft" });
    }
}

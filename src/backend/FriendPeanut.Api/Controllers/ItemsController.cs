using FriendPeanut.Application.Authorization;
﻿using Microsoft.AspNetCore.Authorization;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using FriendPeanut.Application.Services;

namespace FriendPeanut.Api.Controllers
{
    [ApiController]
    [Route("api/v1/items")][Authorize(Policy = PermissionCatalog.StockView)]
    public class ItemsController : ControllerBase
    {
        private readonly IItemService _itemService;

        public ItemsController(IItemService itemService)
        {
            _itemService = itemService;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateItemRequest request, CancellationToken ct)
        {
            var result = await _itemService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var result = await _itemService.GetByIdAsync(id, ct);
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateItemRequest request, CancellationToken ct)
        {
            var result = await _itemService.UpdateAsync(id, request, ct);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
        {
            await _itemService.DeactivateAsync(id, ct);
            return NoContent();
        }

        [HttpGet]
        public async Task<IActionResult> Search([FromQuery] string? query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var results = await _itemService.SearchAsync(query, page, pageSize, ct);
            return Ok(results);
        }
    }
}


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
    [Route("api/v1/inventory")][Authorize(Policy = PermissionCatalog.StockView)]
    public class InventoryController : ControllerBase
    {
        private readonly IReturnService _returnService;
        private readonly IStockCountService _countService;
        private readonly IAdjustmentService _adjustmentService;
        private readonly IReversalService _reversalService;

        public InventoryController(
            IReturnService returnService,
            IStockCountService countService,
            IAdjustmentService adjustmentService,
            IReversalService reversalService)
        {
            _returnService = returnService;
            _countService = countService;
            _adjustmentService = adjustmentService;
            _reversalService = reversalService;
        }

        // INV-09: Returns
        [HttpPost("returns/{returnType}")]
        public async Task<IActionResult> CreateReturn(string returnType, [FromBody] ReturnRequest request, CancellationToken ct)
        {
            var result = await _returnService.CreateReturnAsync(returnType, request, ct);
            return CreatedAtAction(nameof(CreateReturn), new { id = result }, new { id = result });
        }

        // INV-10: Stock Count
        [HttpPost("counts")]
        public async Task<IActionResult> CreateCount([FromBody] StockCountRequest request, CancellationToken ct)
        {
            var result = await _countService.CreateCountAsync(request, ct);
            return CreatedAtAction(nameof(FinalizeCount), new { id = result }, new { id = result });
        }

        [HttpPost("counts/{id}/finalize")]
        public async Task<IActionResult> FinalizeCount(Guid id, CancellationToken ct)
        {
            var result = await _countService.FinalizeCountAsync(id, ct);
            return Ok(new { id = result });
        }

        // INV-11: Adjustments
        [HttpPost("adjustments")]
        public async Task<IActionResult> CreateAdjustment([FromBody] AdjustmentRequest request, CancellationToken ct)
        {
            var result = await _adjustmentService.CreateAdjustmentAsync(request, ct);
            return CreatedAtAction(nameof(CreateAdjustment), new { id = result }, new { id = result });
        }

        // INV-13: Reversals
        [HttpPost("documents/{id}/reverse")]
        public async Task<IActionResult> ReverseDocument(Guid id, [FromQuery] string reason, CancellationToken ct)
        {
            var result = await _reversalService.ReverseDocumentAsync(id, reason, ct);
            return CreatedAtAction(nameof(ReverseDocument), new { id = result }, new { id = result });
        }
    }
}


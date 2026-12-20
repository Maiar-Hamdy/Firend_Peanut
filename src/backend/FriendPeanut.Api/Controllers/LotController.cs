using FriendPeanut.Application.Authorization;
﻿using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// MD-13: Lots and Batches CRUD API
    /// Entity.Id is private set - EF Core will generate Guid automatically
    /// </summary>
    [ApiController]
    [Route("api/v1/lots")]
    [Authorize(Policy = PermissionCatalog.StockView)]
    public class LotController : ControllerBase
    {
        private readonly IMasterDataRepository _repo;
        private readonly IUnitOfWork _uow;

        public LotController(IMasterDataRepository repo, IUnitOfWork uow)
        {
            _repo = repo;
            _uow = uow;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var lot = await _repo.GetLotByIdAsync(id, ct);
            if (lot == null) return NotFound();
            return Ok(lot);
        }

        [HttpGet("by-item/{itemId}")]
        public async Task<IActionResult> GetByItemId(Guid itemId, CancellationToken ct)
        {
            var lots = await _repo.GetLotsByItemIdAsync(itemId, ct);
            return Ok(lots);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] LotRequest request, CancellationToken ct)
        {
            // MD-13: Entity.Id is private set - EF Core will generate Guid automatically
            var lot = new Lot
            {
                LotNumber = request.LotNumber,
                ItemId = request.ItemId,
                ProductionDate = request.ProductionDate,
                ExpiryDate = request.ExpiryDate,
                Status = LotStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            await _repo.AddLotAsync(lot, ct);
            await _uow.SaveChangesAsync(ct);

            // After SaveChanges, lot.Id will be populated by EF Core
            return CreatedAtAction(nameof(GetById), new { id = lot.Id }, lot);
        }
    }

    /// <summary>
    /// Request DTO for creating a Lot
    /// </summary>
    public record LotRequest(
        string LotNumber, 
        Guid ItemId, 
        DateTime ProductionDate, 
        DateTime? ExpiryDate);
}

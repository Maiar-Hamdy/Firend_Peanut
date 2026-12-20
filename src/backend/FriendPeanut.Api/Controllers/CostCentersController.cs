using FriendPeanut.Application.Authorization;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// MD-12: Cost Centers CRUD API
    /// </summary>
    [ApiController]
    [Route("api/v1/cost-centers")]
    [Authorize(Policy = PermissionCatalog.StockView)]
    public class CostCentersController : ControllerBase
    {
        private readonly FriendPeanutDbContext _context;

        public CostCentersController(FriendPeanutDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] bool? activeOnly, CancellationToken ct)
        {
            var query = _context.Set<CostCenter>().AsQueryable();
            if (activeOnly == true) query = query.Where(c => c.IsActive);
            var centers = await query.OrderBy(c => c.Code).ToListAsync(ct);
            return Ok(centers);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var center = await _context.Set<CostCenter>().FirstOrDefaultAsync(c => c.Id == id, ct);
            if (center == null) return NotFound();
            return Ok(center);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCostCenterRequest request, CancellationToken ct)
        {
            // MD-12: Prevent duplicates
            var exists = await _context.Set<CostCenter>().AnyAsync(c => c.Code == request.Code, ct);
            if (exists) return Conflict(new { error = $"الكود {request.Code} مستخدم بالفعل" });

            var center = new CostCenter(Guid.NewGuid(), request.Code, request.Name, request.NameAr);
            await _context.Set<CostCenter>().AddAsync(center, ct);
            await _context.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(GetById), new { id = center.Id }, center);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
        {
            var center = await _context.Set<CostCenter>().FirstOrDefaultAsync(c => c.Id == id, ct);
            if (center == null) return NotFound();
            center.Deactivate();
            await _context.SaveChangesAsync(ct);
            return NoContent();
        }
    }

    public record CreateCostCenterRequest(string Code, string Name, string NameAr);
}

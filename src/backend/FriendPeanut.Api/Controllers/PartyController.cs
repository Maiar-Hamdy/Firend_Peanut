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
    /// MD-11: Unified Customers and Suppliers API
    /// </summary>
    [ApiController]
    [Route("api/v1/parties")]
    [Authorize(Policy = PermissionCatalog.PartnersView)]
    public class PartyController : ControllerBase
    {
        private readonly FriendPeanutDbContext _context;

        public PartyController(FriendPeanutDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] PartyType? type, CancellationToken ct)
        {
            var query = _context.Set<Party>().AsQueryable();
            if (type.HasValue) query = query.Where(p => p.Type == type.Value);
            var parties = await query.OrderBy(p => p.Code).ToListAsync(ct);
            return Ok(parties);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var party = await _context.Set<Party>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
            if (party == null) return NotFound();
            Response.Headers.ETag = $"\"{party.Version}\"";
            return Ok(party);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePartyRequest request, CancellationToken ct)
        {
            // MD-11: Prevent duplicates by Code
            var exists = await _context.Set<Party>().AnyAsync(p => p.Code == request.Code, ct);
            if (exists) return Conflict(new { error = $"الكود {request.Code} مستخدم بالفعل" });

            var party = new Party(Guid.NewGuid(), request.Code, request.Name, request.NameAr, request.Type);
            await _context.Set<Party>().AddAsync(party, ct);
            await _context.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(GetById), new { id = party.Id }, party);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePartyRequest request, CancellationToken ct)
        {
            var party = await _context.Set<Party>().FirstOrDefaultAsync(p => p.Id == id, ct);
            if (party == null) return NotFound();

            var ifMatch = Request.Headers.IfMatch.ToString().Trim();
            if (!string.IsNullOrEmpty(ifMatch) && ifMatch != $"\"{party.Version}\"")
            {
                Response.Headers.ETag = $"\"{party.Version}\"";
                return StatusCode(412, new { error = "ETag mismatch", currentVersion = party.Version });
            }

            party.Update(request.Name, request.NameAr, request.Type);
            await _context.SaveChangesAsync(ct);
            Response.Headers.ETag = $"\"{party.Version}\"";
            return Ok(party);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
        {
            var party = await _context.Set<Party>().FirstOrDefaultAsync(p => p.Id == id, ct);
            if (party == null) return NotFound();
            party.Deactivate();
            await _context.SaveChangesAsync(ct);
            return NoContent();
        }
    }

    public record CreatePartyRequest(string Code, string Name, string NameAr, PartyType Type);
    public record UpdatePartyRequest(string Name, string NameAr, PartyType Type);
}

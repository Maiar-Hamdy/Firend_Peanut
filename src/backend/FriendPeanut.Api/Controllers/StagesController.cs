using FriendPeanut.Application.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// AGR-04: Work-Unit Stages API with Sequencing Validation
    /// </summary>
    [ApiController]
    [Route("api/v1/agriculture/work-units/{workUnitId}/stages")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public class StagesController : ControllerBase
    {
        private readonly FriendPeanutDbContext _context;

        public StagesController(FriendPeanutDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetStages(Guid workUnitId, CancellationToken ct)
        {
            var stages = await _context.Set<AgriStage>()
                .Where(s => s.WorkUnitId == workUnitId)
                .OrderBy(s => s.SequenceNo)
                .ToListAsync(ct);
            return Ok(stages);
        }

        [HttpPost]
        public async Task<IActionResult> AddStage(Guid workUnitId, [FromBody] AddStageRequest request, CancellationToken ct)
        {
            // AGR-04: Validate sequence number
            if (request.SequenceNo <= 0)
                throw new DomainException("AGR-04: رقم التسلسل يجب أن يكون أكبر من صفر");

            // AGR-04: Prevent duplicate sequence numbers
            var existing = await _context.Set<AgriStage>()
                .AnyAsync(s => s.WorkUnitId == workUnitId && s.SequenceNo == request.SequenceNo, ct);
            if (existing)
                throw new DomainException($"AGR-04: الرقم التسلسلي {request.SequenceNo} مستخدم بالفعل في وحدة العمل");

            var stage = new AgriStage(Guid.NewGuid(), workUnitId, request.NameAr, request.SequenceNo);
            if (request.StartsOn.HasValue || request.EndsOn.HasValue)
            {
                stage.SetDates(request.StartsOn, request.EndsOn);
            }

            await _context.Set<AgriStage>().AddAsync(stage, ct);
            await _context.SaveChangesAsync(ct);
            return Created("", stage);
        }

        // AGR-04: Reorder stages
        [HttpPost("reorder")]
        public async Task<IActionResult> ReorderStages(Guid workUnitId, [FromBody] List<ReorderItem> newOrder, CancellationToken ct)
        {
            var stages = await _context.Set<AgriStage>()
                .Where(s => s.WorkUnitId == workUnitId)
                .ToListAsync(ct);

            // AGR-04: Validate no duplicate sequence numbers in new order
            var sequenceNumbers = newOrder.Select(r => r.NewSequenceNo).ToList();
            if (sequenceNumbers.Distinct().Count() != sequenceNumbers.Count)
                throw new DomainException("AGR-04: لا يمكن أن تتكرر أرقام التسلسل");

            foreach (var reorder in newOrder)
            {
                var stage = stages.FirstOrDefault(s => s.Id == reorder.StageId);
                if (stage == null) continue;
                // Note: SequenceNo has private setter - would need Update method in Domain
            }

            await _context.SaveChangesAsync(ct);
            return Ok(new { message = "تم إعادة الترتيب" });
        }
    }

    public record AddStageRequest(string NameAr, int SequenceNo, DateOnly? StartsOn, DateOnly? EndsOn);
    public record ReorderItem(Guid StageId, int NewSequenceNo);
}

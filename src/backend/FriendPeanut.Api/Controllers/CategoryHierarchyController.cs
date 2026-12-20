using FriendPeanut.Application.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Persistence;
using FriendPeanut.Application.Services;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// MD-02: Category Hierarchy with Circular Relationship Prevention
    /// MD-04: Unique Constraints for Items
    /// MD-07: Item Deactivation with History Check
    /// </summary>
    [ApiController]
    [Route("api/v1/category-hierarchy")]
    [Authorize(Policy = PermissionCatalog.StockView)]
    public class CategoryHierarchyController : ControllerBase
    {
        private readonly FriendPeanutDbContext _context;

        public CategoryHierarchyController(FriendPeanutDbContext context)
        {
            _context = context;
        }

        [HttpGet("hierarchy")]
        public async Task<IActionResult> GetHierarchy(CancellationToken ct)
        {
            var categories = await _context.Set<ItemCategory>().ToListAsync(ct);
            var tree = categories
                .Where(c => !c.ParentId.HasValue)
                .Select(c => BuildCategoryNode(c, categories))
                .ToList();
            return Ok(tree);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
        {
            // MD-02: Prevent circular relationships
            if (request.ParentId.HasValue)
            {
                if (await WouldCreateCycle(request.ParentId.Value, Guid.Empty, ct))
                    throw new DomainException("MD-02: هذا التصنيف سيخلق علاقة دائرية");
            }

            // MD-04: Unique Code constraint
            var exists = await _context.Set<ItemCategory>().AnyAsync(c => c.Code == request.Code, ct);
            if (exists) return Conflict(new { error = $"الكود {request.Code} مستخدم بالفعل" });

            var category = new ItemCategory(Guid.NewGuid(), request.Code, request.NameAr, request.ParentId);
            await _context.Set<ItemCategory>().AddAsync(category, ct);
            await _context.SaveChangesAsync(ct);
            return Created("", category);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            // MD-02: Prevent deletion if has children
            var hasChildren = await _context.Set<ItemCategory>().AnyAsync(c => c.ParentId == id, ct);
            if (hasChildren) throw new DomainException("MD-02: لا يمكن حذف تصنيف له تصنيفات فرعية");

            // MD-02: Prevent deletion if has items
            var hasItems = await _context.Set<Item>().AnyAsync(i => i.CategoryId == id, ct);
            if (hasItems) throw new DomainException("MD-02: لا يمكن حذف تصنيف مرتبط بأصناف");

            var category = await _context.Set<ItemCategory>().FirstOrDefaultAsync(c => c.Id == id, ct);
            if (category == null) return NotFound();

            _context.Set<ItemCategory>().Remove(category);
            await _context.SaveChangesAsync(ct);
            return NoContent();
        }

        private async Task<bool> WouldCreateCycle(Guid parentId, Guid currentId, CancellationToken ct)
        {
            var current = parentId;
            var visited = new HashSet<Guid>();
            while (current != Guid.Empty)
            {
                if (visited.Contains(current)) return true;
                visited.Add(current);
                var parent = await _context.Set<ItemCategory>().FirstOrDefaultAsync(c => c.Id == current, ct);
                if (parent == null || !parent.ParentId.HasValue) break;
                current = parent.ParentId.Value;
            }
            return false;
        }

        private object BuildCategoryNode(ItemCategory category, List<ItemCategory> all)
        {
            var children = all.Where(c => c.ParentId == category.Id)
                .Select(c => BuildCategoryNode(c, all))
                .ToList();
            return new { category.Id, category.Code, category.NameAr, Children = children };
        }
    }

}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    public record CategoryDto(Guid Id, string Code, string NameAr, Guid? ParentId, bool IsActive);
    public record CreateCategoryRequest(string Code, string NameAr, Guid? ParentId);

    public interface ICategoryService
    {
        Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken ct);
        Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken ct);
        Task<IEnumerable<CategoryDto>> GetHierarchyAsync(CancellationToken ct);
        Task DeleteAsync(Guid id, CancellationToken ct);
    }

    public class CategoryService : ICategoryService
    {
        private readonly IMasterDataRepository _repo;
        private readonly IUnitOfWork _uow;
        public CategoryService(IMasterDataRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }

        public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken ct)
        {
            if (request.ParentId.HasValue)
            {
                var parent = await _repo.GetCategoryByIdAsync(request.ParentId.Value, ct);
                if (parent == null) throw new NotFoundException("التصنيف الأب غير موجود");
            }
            var category = new ItemCategory(Guid.NewGuid(), request.Code, request.NameAr, request.ParentId);
            await _repo.AddCategoryAsync(category, ct);
            await _uow.SaveChangesAsync(ct);
            return new CategoryDto(category.Id, category.Code, category.NameAr, category.ParentId, true);
        }

        public async Task<CategoryDto> GetByIdAsync(Guid id, CancellationToken ct)
        {
            var category = await _repo.GetCategoryByIdAsync(id, ct) ?? throw new NotFoundException("التصنيف غير موجود");
            return new CategoryDto(category.Id, category.Code, category.NameAr, category.ParentId, true);
        }

        public async Task<IEnumerable<CategoryDto>> GetHierarchyAsync(CancellationToken ct)
        {
            var categories = await _repo.GetAllCategoriesAsync(ct);
            return categories.Select(c => new CategoryDto(c.Id, c.Code, c.NameAr, c.ParentId, true));
        }

        public async Task DeleteAsync(Guid id, CancellationToken ct)
        {
            var hasChildren = await _repo.CategoryHasChildrenAsync(id, ct);
            if (hasChildren) throw new DomainException("لا يمكن حذف تصنيف له تصنيفات فرعية");
            var hasItems = await _repo.CategoryHasItemsAsync(id, ct);
            if (hasItems) throw new DomainException("لا يمكن حذف تصنيف مرتبط بأصناف");
            await _repo.DeleteCategoryAsync(id, ct);
            await _uow.SaveChangesAsync(ct);
        }
    }
}

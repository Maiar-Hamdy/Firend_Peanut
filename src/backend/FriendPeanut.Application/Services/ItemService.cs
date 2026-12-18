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
    public record ItemDto(Guid Id, string Code, string Name, string NameAr, string? BaseUnit, bool IsActive, bool IsRetired);
    public record CreateItemRequest(string Code, string Name, string NameAr, string? BaseUnit, Guid CategoryId);
    public record UpdateItemRequest(string Name, string NameAr, string? BaseUnit);

    public interface IItemService
    {
        Task<ItemDto> CreateAsync(CreateItemRequest request, CancellationToken ct);
        Task<ItemDto> UpdateAsync(Guid id, UpdateItemRequest request, CancellationToken ct);
        Task<ItemDto> GetByIdAsync(Guid id, CancellationToken ct);
        Task<IEnumerable<ItemDto>> SearchAsync(string? query, int page, int pageSize, CancellationToken ct);
        Task DeactivateAsync(Guid id, CancellationToken ct);
        Task<IEnumerable<ItemDto>> SearchByAliasAsync(string aliasName, CancellationToken ct);
    }

    public class ItemService : IItemService
    {
        private readonly IMasterDataRepository _repo;
        private readonly IUnitOfWork _uow;

        public ItemService(IMasterDataRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }

        public async Task<ItemDto> CreateAsync(CreateItemRequest request, CancellationToken ct)
        {
            var existing = await _repo.GetItemByCodeAsync(request.Code, ct);
            if (existing != null) throw new DomainException($"كود الصنف {request.Code} مستخدم بالفعل");

            // استخدام الـ Constructor الأصلي لـ Item
            var item = new Item(Guid.NewGuid(), request.Name, request.Code);
            await _repo.AddItemAsync(item, ct);
            await _uow.SaveChangesAsync(ct);

            return new ItemDto(item.Id, item.Code, item.Name, item.NameAr, request.BaseUnit, true, false);
        }

        public async Task<ItemDto> UpdateAsync(Guid id, UpdateItemRequest request, CancellationToken ct)
        {
            var item = await _repo.GetItemByIdAsync(id, ct) ?? throw new NotFoundException("الصنف غير موجود");
            item.Update(request.Name, request.NameAr, request.BaseUnit ?? "PCS");
            await _repo.UpdateItemAsync(item, ct);
            await _uow.SaveChangesAsync(ct);
            return new ItemDto(item.Id, item.Code, item.Name, item.NameAr, request.BaseUnit, true, false);
        }

        public async Task<ItemDto> GetByIdAsync(Guid id, CancellationToken ct)
        {
            var item = await _repo.GetItemByIdAsync(id, ct) ?? throw new NotFoundException("الصنف غير موجود");
            return new ItemDto(item.Id, item.Code, item.Name, item.NameAr, "PCS", true, false);
        }

        public async Task<IEnumerable<ItemDto>> SearchAsync(string? query, int page, int pageSize, CancellationToken ct)
        {
            if (pageSize > 100) pageSize = 100;
            if (page < 1) page = 1;
            var items = await _repo.SearchItemsAsync(query, page, pageSize, ct);
            return items.Select(i => new ItemDto(i.Id, i.Code, i.Name, i.NameAr, "PCS", true, false));
        }

        
        public async Task<IEnumerable<ItemDto>> SearchByAliasAsync(string aliasName, CancellationToken ct)
        {
            var items = await _repo.SearchItemsByAliasAsync(aliasName, ct);
            return items.Select(i => new ItemDto(i.Id, i.Code, i.Name, i.NameAr, "PCS", i.IsActive, false));
        }

        public async Task DeactivateAsync(Guid id, CancellationToken ct)
        {
            var item = await _repo.GetItemByIdAsync(id, ct) ?? throw new NotFoundException("الصنف غير موجود");
            item.Retire();
            await _repo.UpdateItemAsync(item, ct);
            await _uow.SaveChangesAsync(ct);
        }
    }
}




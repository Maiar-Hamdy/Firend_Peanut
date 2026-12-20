using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.CreateCategory;

public record CreateCategoryCommand(string NameAr, string NameEn, Guid? ParentId = null);

public class CreateCategoryHandler
{
    private readonly IRepository<Category> _repo;
    public CreateCategoryHandler(IRepository<Category> repo) => _repo = repo;

    public async Task<Result<Guid>> HandleAsync(CreateCategoryCommand command, CancellationToken ct)
    {
        var category = new Category(Guid.NewGuid(), command.NameAr, command.NameEn, command.ParentId);
        await _repo.AddAsync(category, ct);
        return Result<Guid>.Success(category.Id);
    }
}

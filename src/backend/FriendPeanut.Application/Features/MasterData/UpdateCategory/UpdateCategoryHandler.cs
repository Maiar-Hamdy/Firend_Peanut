using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.UpdateCategory;

public record UpdateCategoryCommand(Guid Id, string NameAr, string NameEn);

public class UpdateCategoryHandler
{
    private readonly IRepository<Category> _repo;
    public UpdateCategoryHandler(IRepository<Category> repo) => _repo = repo;

    public async Task<Result<bool>> HandleAsync(UpdateCategoryCommand command, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(command.Id, ct);
        if (entity == null) return Result<bool>.Failure("Category not found");
        
        entity.UpdateName(command.NameAr, command.NameEn);
        await _repo.UpdateAsync(entity, ct);
        return Result<bool>.Success(true);
    }
}

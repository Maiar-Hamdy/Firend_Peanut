using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.ApproveCategory;

public record ApproveCategoryCommand(Guid CategoryId);

public class ApproveCategoryHandler
{
    private readonly IRepository<Category> _repo;
    public ApproveCategoryHandler(IRepository<Category> repo) => _repo = repo;

    public async Task<Result<bool>> HandleAsync(ApproveCategoryCommand command, CancellationToken ct)
    {
        var category = await _repo.GetByIdAsync(command.CategoryId, ct);
        if (category == null) return Result<bool>.Failure("Category not found");

        category.Approve();
        
        await _repo.UpdateAsync(category, ct);
        return Result<bool>.Success(true);
    }
}

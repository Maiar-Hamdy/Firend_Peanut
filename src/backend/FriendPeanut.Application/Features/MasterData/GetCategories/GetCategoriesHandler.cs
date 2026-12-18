using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.GetCategories;

public record GetCategoriesQuery;

public class GetCategoriesHandler
{
    private readonly IRepository<Category> _repo;
    public GetCategoriesHandler(IRepository<Category> repo) => _repo = repo;

    public async Task<Result<IReadOnlyList<Category>>> HandleAsync(GetCategoriesQuery query, CancellationToken ct)
    {
        var items = await _repo.ListAsync(ct);
        return Result<IReadOnlyList<Category>>.Success(items.ToList().AsReadOnly());
    }
}

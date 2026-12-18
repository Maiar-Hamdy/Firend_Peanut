using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.GetLots;

public class GetLotsHandler
{
    private readonly IRepository<Lot> _repo;
    public GetLotsHandler(IRepository<Lot> repo) => _repo = repo;

    public async Task<Result<IReadOnlyList<Lot>>> HandleAsync(GetLotsQuery query, CancellationToken ct)
    {
        var items = await _repo.ListAsync(ct);
        return Result<IReadOnlyList<Lot>>.Success(items.ToList().AsReadOnly());
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.GetParties;

public class GetPartiesHandler
{
    private readonly IRepository<Party> _repo;
    public GetPartiesHandler(IRepository<Party> repo) => _repo = repo;

    public async Task<Result<IReadOnlyList<Party>>> HandleAsync(GetPartiesQuery query, CancellationToken ct)
    {
        var items = await _repo.ListAsync(ct);
        return Result<IReadOnlyList<Party>>.Success(items.ToList().AsReadOnly());
    }
}

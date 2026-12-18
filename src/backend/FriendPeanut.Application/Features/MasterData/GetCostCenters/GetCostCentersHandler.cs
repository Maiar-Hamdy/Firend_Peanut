using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.GetCostCenters;

public class GetCostCentersHandler
{
    private readonly IRepository<CostCenter> _repo;
    public GetCostCentersHandler(IRepository<CostCenter> repo) => _repo = repo;

    public async Task<Result<IReadOnlyList<CostCenter>>> HandleAsync(GetCostCentersQuery query, CancellationToken ct)
    {
        var items = await _repo.ListAsync(ct);
        return Result<IReadOnlyList<CostCenter>>.Success(items.ToList().AsReadOnly());
    }
}

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalCosts;

public record AgriculturalCostDto(string CostKind, decimal Amount, DateOnly Date);

public class GetAgriculturalCostsHandler
{
    public async Task<Result<IReadOnlyList<AgriculturalCostDto>>> HandleAsync(
        GetAgriculturalCostsQuery query, CancellationToken ct)
    {
        return Result<IReadOnlyList<AgriculturalCostDto>>.Success(new List<AgriculturalCostDto>());
    }
}



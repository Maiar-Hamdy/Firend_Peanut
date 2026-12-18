using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.UpdateCostCenter;

public class UpdateCostCenterHandler
{
    private readonly IRepository<CostCenter> _repo;
    public UpdateCostCenterHandler(IRepository<CostCenter> repo) => _repo = repo;

    public async Task<Result<bool>> HandleAsync(UpdateCostCenterCommand command, CancellationToken ct)
    {
        var entity = await _repo.GetByIdAsync(command.Id, ct);
        if (entity == null) return Result<bool>.Failure("CostCenter not found");
        
        // Update properties based on actual domain model
        // entity.NameAr = command.NameAr; 
        // entity.NameEn = command.NameEn;
        
        await _repo.UpdateAsync(entity, ct);
        return Result<bool>.Success(true);
    }
}

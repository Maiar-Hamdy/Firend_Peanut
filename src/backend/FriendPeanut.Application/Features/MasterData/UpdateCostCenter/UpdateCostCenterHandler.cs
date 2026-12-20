using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.UpdateCostCenter;

public class UpdateCostCenterHandler
{
    private readonly IRepository<CostCenter> _repo;
    public UpdateCostCenterHandler(IRepository<CostCenter> repo) => _repo = repo;

    public async Task<Result<bool>> HandleAsync(UpdateCostCenterCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.NameEn))
            return Result<bool>.Failure("CostCenter English name is required.");
        if (string.IsNullOrWhiteSpace(command.NameAr))
            return Result<bool>.Failure("CostCenter Arabic name is required.");

        var entity = await _repo.GetByIdAsync(command.Id, ct);
        if (entity == null) return Result<bool>.Failure("CostCenter not found");

        try
        {
            entity.Update(command.NameEn.Trim(), command.NameAr.Trim());
            await _repo.UpdateAsync(entity, ct);
            return Result<bool>.Success(true);
        }
        catch (DomainException ex)
        {
            return Result<bool>.Failure(ex.Message);
        }
    }
}

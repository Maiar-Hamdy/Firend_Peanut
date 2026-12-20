using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.UpdateLot;

public class UpdateLotHandler
{
    private readonly IRepository<Lot> _repo;
    public UpdateLotHandler(IRepository<Lot> repo) => _repo = repo;

    public async Task<Result<bool>> HandleAsync(UpdateLotCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.LotNumber))
            return Result<bool>.Failure("LotNumber is required.");

        var entity = await _repo.GetByIdAsync(command.Id, ct);
        if (entity == null) return Result<bool>.Failure("Lot not found");

        entity.LotNumber = command.LotNumber.Trim();
        entity.Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim();

        await _repo.UpdateAsync(entity, ct);
        return Result<bool>.Success(true);
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.CreateLot;

public record CreateLotCommand(string LotNumber, Guid ItemId, DateTime ProductionDate, DateTime? ExpiryDate);

public class CreateLotValidator : AbstractValidator<CreateLotCommand>
{
    public CreateLotValidator()
    {
        RuleFor(x => x.LotNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.ProductionDate).LessThanOrEqualTo(DateTime.UtcNow);
    }
}

public class CreateLotHandler : ICommandHandler<CreateLotCommand, Result<Guid>>
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<Lot> _repo;
    public CreateLotHandler(FriendPeanut.Domain.Abstractions.IRepository<Lot> repo) => _repo = repo;

    public async Task<Result<Guid>> HandleAsync(CreateLotCommand command, CancellationToken cancellationToken)
    {
        var lot = new Lot
        {
            LotNumber = command.LotNumber,
            ItemId = command.ItemId,
            ProductionDate = command.ProductionDate,
            ExpiryDate = command.ExpiryDate,
            Status = LotStatus.Active
        };

        await _repo.AddAsync(lot, cancellationToken);
        return Result<Guid>.Success(lot.Id);
    }
}



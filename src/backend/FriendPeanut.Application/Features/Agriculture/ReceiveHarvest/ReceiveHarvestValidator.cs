using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;

public class ReceiveHarvestValidator : AbstractValidator<ReceiveHarvestCommand>
{
    public ReceiveHarvestValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.WorkUnitId).NotEmpty();
        RuleFor(x => x.QuantityBase).GreaterThan(0);
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.LotId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.ReceivedBy).NotEmpty();
    }
}

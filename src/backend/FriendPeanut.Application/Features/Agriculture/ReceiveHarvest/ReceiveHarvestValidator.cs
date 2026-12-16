using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;

public class ReceiveHarvestValidator : AbstractValidator<ReceiveHarvestCommand>
{
    public ReceiveHarvestValidator()
    {
        RuleFor(x => x.QuantityBase).GreaterThan(0).WithMessage("Quantity must be greater than zero.");
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.CreatedBy).NotEmpty();
    }
}

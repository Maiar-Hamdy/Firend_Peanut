using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ManageTransport;

public class ManageTransportValidator : AbstractValidator<ManageTransportCommand>
{
    public ManageTransportValidator()
    {
        RuleFor(x => x.TripNo).NotEmpty().MaximumLength(60);
        RuleFor(x => x.VehicleId).NotEmpty();
        RuleFor(x => x.CostAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LoadQuantity).GreaterThan(0).When(x => x.LoadQuantity.HasValue);
    }
}

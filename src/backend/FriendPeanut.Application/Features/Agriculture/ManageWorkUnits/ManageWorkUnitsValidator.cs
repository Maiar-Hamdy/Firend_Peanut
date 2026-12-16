using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ManageWorkUnits;

public class ManageWorkUnitsValidator : AbstractValidator<ManageWorkUnitsCommand>
{
    public ManageWorkUnitsValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(160);
        RuleFor(x => x.AreaFeddan).GreaterThan(0);
        RuleFor(x => x.SeasonId).NotEmpty();
    }
}

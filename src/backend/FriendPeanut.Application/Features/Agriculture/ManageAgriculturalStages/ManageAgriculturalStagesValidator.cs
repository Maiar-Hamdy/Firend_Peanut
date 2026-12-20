using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ManageAgriculturalStages;

public class ManageAgriculturalStagesValidator : AbstractValidator<ManageAgriculturalStagesCommand>
{
    public ManageAgriculturalStagesValidator()
    {
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(160);
        RuleFor(x => x.SequenceNo).GreaterThan(0);
        RuleFor(x => x.WorkUnitId).NotEmpty();
    }
}

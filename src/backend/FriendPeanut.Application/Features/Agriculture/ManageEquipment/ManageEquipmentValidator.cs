using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ManageEquipment;

public class ManageEquipmentValidator : AbstractValidator<ManageEquipmentCommand>
{
    public ManageEquipmentValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(160);
    }
}

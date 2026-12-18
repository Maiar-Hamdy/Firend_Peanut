using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.RecordEquipmentUsage;

public class RecordEquipmentUsageValidator : AbstractValidator<RecordEquipmentUsageCommand>
{
    public RecordEquipmentUsageValidator()
    {
        RuleFor(x => x.Hours).GreaterThan(0);
        RuleFor(x => x.CostAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EquipmentId).NotEmpty();
        RuleFor(x => x.AgriStageId).NotEmpty();
    }
}

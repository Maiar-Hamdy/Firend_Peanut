using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.IssueStageInputs;

public class IssueStageInputsValidator : AbstractValidator<IssueStageInputsCommand>
{
    public IssueStageInputsValidator()
    {
        RuleFor(x => x.QuantityBase).GreaterThan(0);
        RuleFor(x => x.StageId).NotEmpty();
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.LotId).NotEmpty();
    }
}

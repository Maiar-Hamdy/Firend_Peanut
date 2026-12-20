using FluentValidation;

namespace FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;

public class ReconcileSortingOrderValidator : AbstractValidator<ReconcileSortingOrderCommand>
{
    public ReconcileSortingOrderValidator()
    {
        RuleFor(x => x.SortingOrderId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).SetValidator(new ReconcileLineValidator());
    }
}

public class ReconcileLineValidator : AbstractValidator<ReconcileLine>
{
    public ReconcileLineValidator()
    {
        RuleFor(x => x.InputQuantity).GreaterThan(0);
        RuleFor(x => x.Outputs).NotEmpty();
        RuleFor(x => x.LossQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LossReason).NotEmpty().When(x => x.LossQuantity > 0);
    }
}

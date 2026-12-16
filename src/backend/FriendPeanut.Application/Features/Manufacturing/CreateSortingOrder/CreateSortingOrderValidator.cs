using FluentValidation;

namespace FriendPeanut.Application.Features.Manufacturing.CreateSortingOrder;

public class CreateSortingOrderValidator : AbstractValidator<CreateSortingOrderCommand>
{
    public CreateSortingOrderValidator()
    {
        RuleFor(x => x.FactoryId).NotEmpty();
        RuleFor(x => x.ResponsibleUserId).NotEmpty();
        RuleFor(x => x.CreatedBy).NotEmpty();
    }
}

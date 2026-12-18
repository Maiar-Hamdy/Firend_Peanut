using FluentValidation;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;

public class PostSortingOrderValidator : AbstractValidator<PostSortingOrderCommand>
{
    public PostSortingOrderValidator()
    {
        RuleFor(x => x.SortingOrderId).NotEmpty();
        RuleFor(x => x.PostedBy).NotEmpty();
    }
}

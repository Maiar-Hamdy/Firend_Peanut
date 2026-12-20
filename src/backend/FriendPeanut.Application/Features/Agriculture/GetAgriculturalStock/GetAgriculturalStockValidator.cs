using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalStock;

public class GetAgriculturalStockValidator : AbstractValidator<GetAgriculturalStockQuery>
{
    public GetAgriculturalStockValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

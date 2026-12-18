using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.GetAgriculturalCosts;

public class GetAgriculturalCostsValidator : AbstractValidator<GetAgriculturalCostsQuery>
{
    public GetAgriculturalCostsValidator()
    {
        // Optional filters - no mandatory validation
    }
}

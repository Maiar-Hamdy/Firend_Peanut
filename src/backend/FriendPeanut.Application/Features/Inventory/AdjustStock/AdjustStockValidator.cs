using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public class AdjustStockValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockValidator()
    {
        RuleFor(x => x.QuantityDelta).NotEqual(0).WithMessage("Quantity delta cannot be zero.");
        RuleFor(x => x.Reason).NotEmpty().When(x => x.QuantityDelta < 0 || x.AllowNegative);
    }
}

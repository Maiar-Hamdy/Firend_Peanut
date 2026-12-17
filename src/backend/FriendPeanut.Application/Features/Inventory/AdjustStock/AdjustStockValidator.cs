using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public class AdjustStockValidator : AbstractValidator<AdjustStockCommand>
{
    public AdjustStockValidator()
    {
        RuleFor(x => x.ItemId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        // FIXED: QuantityDelta → AdjustmentAmount
        RuleFor(x => x.AdjustmentAmount).NotEqual(0m).WithMessage("Adjustment amount cannot be zero.");
        RuleFor(x => x.AdjustedBy).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(500).When(x => !string.IsNullOrEmpty(x.Reason));
    }
}

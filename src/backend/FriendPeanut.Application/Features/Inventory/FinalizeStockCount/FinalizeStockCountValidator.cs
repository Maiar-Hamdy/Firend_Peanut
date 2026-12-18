using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.FinalizeStockCount;

public class FinalizeStockCountValidator : AbstractValidator<FinalizeStockCountCommand>
{
    public FinalizeStockCountValidator()
    {
        RuleFor(x => x.StockCountId).NotEmpty();
        RuleFor(x => x.FinalizedBy).NotEmpty();
    }
}

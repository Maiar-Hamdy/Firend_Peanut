using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.ReturnStock;

public class ReturnStockValidator : AbstractValidator<ReturnStockCommand>
{
    public ReturnStockValidator()
    {
        RuleFor(x => x.QuantityBase).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(600);
        RuleFor(x => x.OriginalDocumentId).NotEmpty();
    }
}

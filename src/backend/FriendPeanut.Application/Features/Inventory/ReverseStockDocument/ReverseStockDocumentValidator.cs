using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.ReverseStockDocument;

public class ReverseStockDocumentValidator : AbstractValidator<ReverseStockDocumentCommand>
{
    public ReverseStockDocumentValidator()
    {
        RuleFor(x => x.OriginalDocumentId).NotEmpty();
        RuleFor(x => x.ReversedByUserId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(600);
    }
}


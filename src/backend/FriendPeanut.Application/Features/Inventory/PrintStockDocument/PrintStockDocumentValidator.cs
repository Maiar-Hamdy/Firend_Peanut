using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.PrintStockDocument;

public class PrintStockDocumentValidator : AbstractValidator<PrintStockDocumentCommand>
{
    public PrintStockDocumentValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.Format).NotEmpty().Must(f => f is "PDF" or "HTML");
    }
}

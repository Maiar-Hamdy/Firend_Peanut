using FluentValidation;

namespace FriendPeanut.Application.Features.Inventory.AttachDocument;

public class AttachDocumentValidator : AbstractValidator<AttachDocumentCommand>
{
    public AttachDocumentValidator()
    {
        RuleFor(x => x.DocumentId).NotEmpty();
        RuleFor(x => x.OriginalName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ByteCount).GreaterThan(0).LessThanOrEqualTo(10 * 1024 * 1024); // 10MB max
    }
}

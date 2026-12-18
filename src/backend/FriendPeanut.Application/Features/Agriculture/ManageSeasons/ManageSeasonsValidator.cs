using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ManageSeasons;

public class ManageSeasonsValidator : AbstractValidator<ManageSeasonsCommand>
{
    public ManageSeasonsValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Action).Must(a => a is "Create" or "Update" or "Activate" or "Close");
    }
}

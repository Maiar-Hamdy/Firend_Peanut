using FluentValidation;

namespace FriendPeanut.Application.Features.Agriculture.ManageAgriculturalCash;

public class ManageAgriculturalCashValidator : AbstractValidator<ManageAgriculturalCashCommand>
{
    public ManageAgriculturalCashValidator()
    {
        RuleFor(x => x.Amount).NotEqual(0);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(600);
        RuleFor(x => x.CashBankAccountId).NotEmpty();
    }
}

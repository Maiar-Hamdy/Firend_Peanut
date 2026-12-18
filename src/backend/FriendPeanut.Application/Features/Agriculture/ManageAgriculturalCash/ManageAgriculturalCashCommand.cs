using System;

namespace FriendPeanut.Application.Features.Agriculture.ManageAgriculturalCash;

public record ManageAgriculturalCashCommand(
    Guid CashBankAccountId,
    decimal Amount,
    string Description,
    Guid ManagedBy
);

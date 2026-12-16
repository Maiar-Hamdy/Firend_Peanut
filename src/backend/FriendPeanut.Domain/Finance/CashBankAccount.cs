using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Finance;

public class CashBankAccount : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public string AccountKind { get; private set; } = null!;
    public Guid LedgerAccountId { get; private set; }
    public bool IsAgricultural { get; private set; }
    public bool IsActive { get; private set; }

    private CashBankAccount() { }

    public CashBankAccount(Guid id, string code, string nameAr, string accountKind, Guid ledgerAccountId, bool isAgricultural = false) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        AccountKind = accountKind == "CASH" || accountKind == "BANK"
            ? accountKind
            : throw new Common.Exceptions.DomainException("Account kind must be CASH or BANK.");
        LedgerAccountId = ledgerAccountId;
        IsAgricultural = isAgricultural;
        IsActive = true;
    }
}

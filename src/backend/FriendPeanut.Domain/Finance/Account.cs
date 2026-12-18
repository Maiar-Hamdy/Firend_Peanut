using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Domain.Finance;

public enum AccountType
{
    Asset,
    Liability,
    Equity,
    Revenue,
    Expense,
    Cash,
    Bank,
    Receivable,
    Payable
}

public class Account : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string NameAr { get; private set; } = null!;
    public AccountType Type { get; private set; }
    public string CurrencyCode { get; private set; } = "EGP";
    public bool IsPostingAllowed { get; private set; } = true;
    public bool IsActive { get; private set; } = true;
    public Guid? ParentAccountId { get; private set; }

    private Account() { }

    public Account(Guid id, string code, string name, string nameAr, AccountType type, string currencyCode, Guid? parentAccountId = null) : base(id)
    {
        Code = Guard.AgainstNullOrWhiteSpace(code, nameof(code));
        Name = Guard.AgainstNullOrWhiteSpace(name, nameof(name));
        NameAr = Guard.AgainstNullOrWhiteSpace(nameAr, nameof(nameAr));
        Type = type;
        CurrencyCode = Guard.AgainstNullOrWhiteSpace(currencyCode, nameof(currencyCode));
        ParentAccountId = parentAccountId;
        IsPostingAllowed = true;
        IsActive = true;
    }

    public void EnsurePostingAllowed()
    {
        if (!IsActive) throw new DomainException("Account is inactive.");
        if (!IsPostingAllowed) throw new DomainException("Account does not allow posting.");
    }

    public void Deactivate() => IsActive = false;
    public void BlockPosting() => IsPostingAllowed = false;
}

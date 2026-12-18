using System;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Domain.Finance;

public class AccountingPeriod
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime StartDateUtc { get; private set; }
    public DateTime EndDateUtc { get; private set; }
    public bool IsClosed { get; private set; }

    private AccountingPeriod() { }

    public AccountingPeriod(string name, DateTime startDateUtc, DateTime endDateUtc)
    {
        if (endDateUtc <= startDateUtc) throw new DomainException("End date must be after start date.");
        Id = Guid.NewGuid();
        Name = name.Trim();
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        IsClosed = false;
    }

    public void EnsureOpenForMutation(DateTime transactionDateUtc)
    {
        if (IsClosed) throw new DomainException($"Accounting period '{Name}' is closed. Mutations are rejected.");
        if (transactionDateUtc < StartDateUtc || transactionDateUtc > EndDateUtc)
            throw new DomainException($"Transaction date {transactionDateUtc:yyyy-MM-dd} is outside the active period '{Name}'.");
    }

    public void Close() => IsClosed = true;
}

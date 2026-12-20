using FriendPeanut.Application.Features.Finance.Accounts;
using FriendPeanut.Application.Features.Finance.Capital;
using FriendPeanut.Application.Features.Finance.Expenses;
using FriendPeanut.Application.Features.Finance.OpeningBalances;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Finance.Advanced;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Infrastructure.Persistence.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly FriendPeanutDbContext _db;
    public AccountRepository(FriendPeanutDbContext db) { _db = db; }
    public async Task<Account?> GetByCodeAsync(string code, CancellationToken ct) => await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Code == code, ct);
    public async Task AddAsync(Account account, CancellationToken ct) => await _db.Accounts.AddAsync(account, ct);
    public async Task SaveChangesAsync(CancellationToken ct) => await _db.SaveChangesAsync(ct);
}

public class AccountingPeriodRepository : IPeriodRepository
{
    private readonly FriendPeanutDbContext _db;
    public AccountingPeriodRepository(FriendPeanutDbContext db) { _db = db; }
    public async Task<AccountingPeriod?> GetByIdAsync(Guid id, CancellationToken ct) => await _db.Set<AccountingPeriod>().FirstOrDefaultAsync(p => p.Id == id, ct);
    public async Task SaveChangesAsync(CancellationToken ct) => await _db.SaveChangesAsync(ct);
}

public class OpeningBalanceRepository : IOpeningBalanceRepository
{
    private readonly FriendPeanutDbContext _db;
    public OpeningBalanceRepository(FriendPeanutDbContext db) { _db = db; }
    public async Task<OpeningBalance?> GetByIdAsync(Guid id, CancellationToken ct) => await _db.Set<OpeningBalance>().FirstOrDefaultAsync(o => o.Id == id, ct);
    public async Task SaveChangesAsync(CancellationToken ct) => await _db.SaveChangesAsync(ct);
}

public class ExpenseRepository : IExpenseRepository
{
    private readonly FriendPeanutDbContext _db;
    public ExpenseRepository(FriendPeanutDbContext db) { _db = db; }
    public async Task<bool> ExistsByAgriculturalPayoutIdAsync(Guid payoutId, CancellationToken ct) => await _db.Set<Expense>().AnyAsync(e => e.AgriculturalPayoutId == payoutId, ct);
    public async Task AddAsync(Expense expense, CancellationToken ct) => await _db.Set<Expense>().AddAsync(expense, ct);
    public async Task SaveChangesAsync(CancellationToken ct) => await _db.SaveChangesAsync(ct);
}

public class CapitalMovementRepository : ICapitalMovementRepository
{
    private readonly FriendPeanutDbContext _db;
    public CapitalMovementRepository(FriendPeanutDbContext db) { _db = db; }
    public async Task AddAsync(PartnerCapitalMovement movement, CancellationToken ct) => await _db.Set<PartnerCapitalMovement>().AddAsync(movement, ct);
    public async Task SaveChangesAsync(CancellationToken ct) => await _db.SaveChangesAsync(ct);
}

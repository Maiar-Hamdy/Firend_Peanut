using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Finance.Accounts;
using FriendPeanut.Application.Features.Finance.Capital;
using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Application.Features.Finance.Expenses;
using FriendPeanut.Application.Features.Finance.Journals;
using FriendPeanut.Application.Features.Finance.Parties;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Finance.Advanced;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Api.Controllers.Canonical;

[ApiController]
[Authorize]
[Route("finance")]
[Route("api/v1/finance")]
public sealed class CanonicalFinanceController : ControllerBase
{
    private readonly FriendPeanutDbContext _db;
    private readonly CreateAccountHandler _createAccount;
    private readonly CreateJournalHandler _createJournal;
    private readonly ApproveJournalHandler _approveJournal;
    private readonly PostJournalHandler _postJournal;
    private readonly ReverseJournalHandler _reverseJournal;
    private readonly CreateCashDocumentHandler _createCashDocument;
    private readonly ApproveCashDocumentHandler _approveCashDocument;
    private readonly PostCashDocumentHandler _postCashDocument;
    private readonly CancelCashDocumentHandler _cancelCashDocument;
    private readonly CreatePartyHandler _createParty;
    private readonly RecordExpenseHandler _recordExpense;
    private readonly RecordCapitalMovementHandler _recordCapitalMovement;

    public CanonicalFinanceController(
        FriendPeanutDbContext db,
        CreateAccountHandler createAccount,
        CreateJournalHandler createJournal,
        ApproveJournalHandler approveJournal,
        PostJournalHandler postJournal,
        ReverseJournalHandler reverseJournal,
        CreateCashDocumentHandler createCashDocument,
        ApproveCashDocumentHandler approveCashDocument,
        PostCashDocumentHandler postCashDocument,
        CancelCashDocumentHandler cancelCashDocument,
        CreatePartyHandler createParty,
        RecordExpenseHandler recordExpense,
        RecordCapitalMovementHandler recordCapitalMovement)
    {
        _db = db;
        _createAccount = createAccount;
        _createJournal = createJournal;
        _approveJournal = approveJournal;
        _postJournal = postJournal;
        _reverseJournal = reverseJournal;
        _createCashDocument = createCashDocument;
        _approveCashDocument = approveCashDocument;
        _postCashDocument = postCashDocument;
        _cancelCashDocument = cancelCashDocument;
        _createParty = createParty;
        _recordExpense = recordExpense;
        _recordCapitalMovement = recordCapitalMovement;
    }

    [HttpGet("accounts")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetAccounts(CancellationToken ct)
    {
        var items = await _db.Accounts.AsNoTracking()
            .OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.NameAr, Type = x.Type.ToString(), x.CurrencyCode, x.IsPostingAllowed, x.IsActive, x.ParentAccountId, x.Version })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpGet("accounts/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetAccountById(Guid id, CancellationToken ct)
    {
        var x = await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
        if (x is null) return Problem(title: "Account not found.", statusCode: StatusCodes.Status404NotFound);
        SetEtag(x.Version);
        return Ok(new { x.Id, x.Code, x.Name, x.NameAr, Type = x.Type.ToString(), x.CurrencyCode, x.IsPostingAllowed, x.IsActive, x.ParentAccountId, x.Version });
    }

    [HttpPost("accounts")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountCommand command, CancellationToken ct)
    {
        _ = Request.Headers["Idempotency-Key"].ToString(); // accepted harmlessly; handler has no idempotency parameter
        try
        {
            var result = await _createAccount.HandleAsync(command, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex)
        {
            if (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                return Problem(title: "Account conflict.", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            return Problem(title: "Invalid account.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("journals/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetJournalById(Guid id, CancellationToken ct)
    {
        var j = await _db.JournalEntries.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (j is null) return Problem(title: "Journal not found.", statusCode: StatusCodes.Status404NotFound);
        SetEtag(j.Version);
        return Ok(MapJournal(j));
    }

    [HttpPost("journals")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateJournal([FromBody] CreateJournalCommand command, CancellationToken ct)
    {
        try
        {
            var key = GetIdempotencyKey();
            var cmd = !string.IsNullOrWhiteSpace(key) ? command with { IdempotencyKey = key } : command;
            var result = await _createJournal.HandleAsync(cmd, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex)
        {
            return Problem(title: "Invalid journal.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("journals/{id:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> ApproveJournal(Guid id, CancellationToken ct)
    {
        var entity = await _db.JournalEntries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Problem(title: "Journal not found.", statusCode: StatusCodes.Status404NotFound);
        var pre = CheckIfMatch(entity.Version);
        if (pre is not null) return pre;
        try { await _approveJournal.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(title: "Journal approval failed.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest); }
    }

    [HttpPost("journals/{id:guid}/post")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> PostJournal(Guid id, CancellationToken ct)
    {
        var entity = await _db.JournalEntries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Problem(title: "Journal not found.", statusCode: StatusCodes.Status404NotFound);
        var pre = CheckIfMatch(entity.Version);
        if (pre is not null) return pre;
        try { await _postJournal.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(title: "Journal post failed.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest); }
    }

    [HttpPost("journals/{id:guid}/reverse")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> ReverseJournal(Guid id, CancellationToken ct)
    {
        var entity = await _db.JournalEntries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Problem(title: "Journal not found.", statusCode: StatusCodes.Status404NotFound);
        var pre = CheckIfMatch(entity.Version);
        if (pre is not null) return pre;
        try { var result = await _reverseJournal.HandleAsync(id, ct); return StatusCode(StatusCodes.Status201Created, result); }
        catch (DomainException ex) { return Problem(title: "Journal reversal failed.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest); }
    }

    [HttpGet("cash-documents/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetCashDocumentById(Guid id, CancellationToken ct)
    {
        var d = await _db.CashDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return Problem(title: "Cash document not found.", statusCode: StatusCodes.Status404NotFound);
        SetEtag(d.Version);
        return Ok(MapCashDocument(d));
    }

    [HttpPost("cash-documents")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateCashDocument([FromBody] CreateCashDocumentCommand command, CancellationToken ct)
    {
        try
        {
            var key = GetIdempotencyKey();
            var cmd = !string.IsNullOrWhiteSpace(key) ? command with { IdempotencyKey = key } : command;
            var result = await _createCashDocument.HandleAsync(cmd, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex)
        {
            return Problem(title: "Invalid cash document.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("cash-documents/{id:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> ApproveCashDocument(Guid id, CancellationToken ct)
    {
        var entity = await _db.CashDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Problem(title: "Cash document not found.", statusCode: StatusCodes.Status404NotFound);
        var pre = CheckIfMatch(entity.Version);
        if (pre is not null) return pre;
        try { await _approveCashDocument.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(title: "Cash document approval failed.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest); }
    }

    [HttpPost("cash-documents/{id:guid}/post")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> PostCashDocument(Guid id, CancellationToken ct)
    {
        var entity = await _db.CashDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Problem(title: "Cash document not found.", statusCode: StatusCodes.Status404NotFound);
        var pre = CheckIfMatch(entity.Version);
        if (pre is not null) return pre;
        try { await _postCashDocument.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(title: "Cash document post failed.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest); }
    }

    [HttpPost("cash-documents/{id:guid}/cancel")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CancelCashDocument(Guid id, CancellationToken ct)
    {
        var entity = await _db.CashDocuments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null) return Problem(title: "Cash document not found.", statusCode: StatusCodes.Status404NotFound);
        var pre = CheckIfMatch(entity.Version);
        if (pre is not null) return pre;
        try { await _cancelCashDocument.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return Problem(title: "Cash document cancel failed.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest); }
    }

    [HttpGet("parties")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetParties(CancellationToken ct)
    {
        var parties = await _db.Parties.AsNoTracking().OrderBy(x => x.Code).ToListAsync(ct);
        var profiles = await _db.PartyFinancialProfiles.AsNoTracking().ToListAsync(ct);
        var profileByParty = profiles.ToDictionary(x => x.PartyId, x => x);
        var result = parties.Select(p =>
        {
            profileByParty.TryGetValue(p.Id, out var fp);
            return new
            {
                p.Id,
                p.Code,
                p.Name,
                p.NameAr,
                Type = p.Type.ToString(),
                p.TaxNumber,
                p.Phone,
                p.Email,
                p.Address,
                p.IsActive,
                p.Version,
                CreditLimit = fp?.CreditLimit ?? 0m,
                FinancialTaxNumber = fp?.TaxNumber
            };
        });
        return Ok(result);
    }

    [HttpGet("parties/{id:guid}")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetPartyById(Guid id, CancellationToken ct)
    {
        var p = await _db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return Problem(title: "Party not found.", statusCode: StatusCodes.Status404NotFound);
        var fp = await _db.PartyFinancialProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.PartyId == id, ct);
        SetEtag(p.Version);
        return Ok(new
        {
            p.Id,
            p.Code,
            p.Name,
            p.NameAr,
            Type = p.Type.ToString(),
            p.TaxNumber,
            p.Phone,
            p.Email,
            p.Address,
            p.IsActive,
            p.Version,
            CreditLimit = fp?.CreditLimit ?? 0m,
            FinancialTaxNumber = fp?.TaxNumber
        });
    }

    [HttpPost("parties")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateParty([FromBody] CreatePartyCommand command, CancellationToken ct)
    {
        try
        {
            var result = await _createParty.HandleAsync(command, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex)
        {
            if (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                return Problem(title: "Party conflict.", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            return Problem(title: "Invalid party.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("currencies")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetCurrencies(CancellationToken ct)
    {
        var items = await _db.Set<Currency>().AsNoTracking()
            .OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.IsBaseCurrency, x.ConversionRateToBase, x.RateEffectiveDateUtc })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("currencies")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateCurrency([FromBody] CreateCurrencyRequest request, CancellationToken ct)
    {
        try
        {
            var normalizedCode = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
            var exists = await _db.Set<Currency>().AnyAsync(x => x.Code == normalizedCode, ct);
            if (exists)
                return Problem(title: "Currency conflict.", detail: $"Currency '{normalizedCode}' already exists.", statusCode: StatusCodes.Status409Conflict);

            var currency = new Currency(request.Code ?? string.Empty, request.Name ?? string.Empty, request.IsBaseCurrency, request.ConversionRateToBase);
            await _db.Set<Currency>().AddAsync(currency, ct);
            await _db.SaveChangesAsync(ct);
            return StatusCode(StatusCodes.Status201Created, new { currency.Id, currency.Code, currency.Name, currency.IsBaseCurrency, currency.ConversionRateToBase, currency.RateEffectiveDateUtc });
        }
        catch (DomainException ex)
        {
            return Problem(title: "Invalid currency.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("exchange-rates")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetExchangeRates([FromQuery] Guid? currencyId, CancellationToken ct)
    {
        var query = _db.CurrencyRateHistories.AsNoTracking().AsQueryable();
        if (currencyId.HasValue) query = query.Where(x => x.CurrencyId == currencyId.Value);
        var items = await query.OrderByDescending(x => x.EffectiveFromUtc)
            .Select(x => new { x.Id, x.CurrencyId, x.Rate, x.EffectiveFromUtc, x.EffectiveToUtc, x.IsApproved, x.ApprovedBy, x.ApprovedAtUtc, x.Version })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("exchange-rates")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateExchangeRate([FromBody] CreateExchangeRateRequest request, CancellationToken ct)
    {
        try
        {
            var currencyExists = await _db.Set<Currency>().AnyAsync(x => x.Id == request.CurrencyId, ct);
            if (!currencyExists)
                return Problem(title: "Currency not found.", detail: "Currency for exchange rate was not found.", statusCode: StatusCodes.Status404NotFound);

            var effectiveFromUtc = request.EffectiveFromUtc == default ? DateTime.UtcNow : request.EffectiveFromUtc;
            var rate = new CurrencyRateHistory(Guid.NewGuid(), request.CurrencyId, request.Rate, effectiveFromUtc);
            await _db.CurrencyRateHistories.AddAsync(rate, ct);
            await _db.SaveChangesAsync(ct);
            return StatusCode(StatusCodes.Status201Created, new { rate.Id, rate.CurrencyId, rate.Rate, rate.EffectiveFromUtc, rate.EffectiveToUtc, rate.IsApproved, rate.ApprovedBy, rate.ApprovedAtUtc, rate.Version });
        }
        catch (DomainException ex)
        {
            return Problem(title: "Invalid exchange rate.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("expenses")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetExpenses(CancellationToken ct)
    {
        var items = await _db.Expenses.AsNoTracking()
            .OrderByDescending(x => x.ExpenseDateUtc)
            .Select(x => new { x.Id, x.ReferenceNumber, x.CostCenterId, x.Amount, x.ExpenseDateUtc, x.Description, x.AgriculturalPayoutId, x.Version })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("expenses")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateExpense([FromBody] RecordExpenseCommand command, CancellationToken ct)
    {
        try
        {
            await _recordExpense.HandleAsync(command, ct);
            var created = await _db.Expenses.AsNoTracking()
                .Where(x => x.ReferenceNumber == command.ReferenceNumber && x.CostCenterId == command.CostCenterId && x.Amount == command.Amount && x.ExpenseDateUtc == command.ExpenseDateUtc)
                .OrderByDescending(x => x.ExpenseDateUtc)
                .Select(x => new { x.Id, x.ReferenceNumber, x.CostCenterId, x.Amount, x.ExpenseDateUtc, x.Description, x.AgriculturalPayoutId, x.Version })
                .FirstOrDefaultAsync(ct);
            if (created is null)
                return StatusCode(StatusCodes.Status201Created, new { message = "Expense recorded." });
            return StatusCode(StatusCodes.Status201Created, created);
        }
        catch (DomainException ex)
        {
            if (ex.Message.Contains("already been recorded", StringComparison.OrdinalIgnoreCase))
                return Problem(title: "Expense conflict.", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            return Problem(title: "Invalid expense.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("partners")]
    [Authorize(Policy = PermissionCatalog.PartnersView)]
    public async Task<IActionResult> GetPartners(CancellationToken ct)
    {
        // No Partner domain entity exists; partners are represented as Parties with capital movements (PartyId).
        var movements = await _db.PartnerCapitalMovements.AsNoTracking().ToListAsync(ct);
        var partnerIds = movements.Select(x => x.PartyId).Distinct().ToList();
        var parties = await _db.Parties.AsNoTracking().Where(x => partnerIds.Contains(x.Id)).ToListAsync(ct);
        var partyById = parties.ToDictionary(x => x.Id);
        var result = partnerIds.Select(id =>
        {
            partyById.TryGetValue(id, out var p);
            var total = movements.Where(m => m.PartyId == id).Sum(m => string.Equals(m.MovementType, "Withdrawal", StringComparison.OrdinalIgnoreCase) ? -m.Amount : m.Amount);
            return new
            {
                PartnerId = id,
                PartyCode = p?.Code,
                PartyName = p?.Name,
                PartyNameAr = p?.NameAr,
                CapitalBalance = total,
                MovementCount = movements.Count(m => m.PartyId == id)
            };
        }).OrderBy(x => x.PartyCode).ToList();
        return Ok(result);
    }

    [HttpPost("partners")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreatePartner([FromBody] CreatePartyCommand command, CancellationToken ct)
    {
        // No Partner domain entity exists. Partner records are represented by Party (real domain entity) for capital movements.
        try
        {
            var result = await _createParty.HandleAsync(command, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex)
        {
            if (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
                return Problem(title: "Partner conflict.", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            return Problem(title: "Invalid partner.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("partners/{id:guid}/capital")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> AddPartnerCapital(Guid id, [FromBody] PartnerCapitalRequest request, CancellationToken ct)
    {
        try
        {
            var party = await _db.Parties.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            if (party is null) return Problem(title: "Partner not found.", detail: "Party/partner was not found.", statusCode: StatusCodes.Status404NotFound);
            var cmd = new RecordCapitalMovementCommand(id, request.Type ?? string.Empty, request.Amount, request.MovementDateUtc == default ? DateTime.UtcNow : request.MovementDateUtc, request.EvidenceReference ?? string.Empty);
            await _recordCapitalMovement.HandleAsync(cmd, ct);
            var movement = await _db.PartnerCapitalMovements.AsNoTracking()
                .Where(x => x.PartyId == id && x.Amount == request.Amount && x.MovementType == cmd.Type)
                .OrderByDescending(x => x.MovementDateUtc)
                .Select(x => new { x.Id, x.PartyId, x.Amount, x.MovementType, x.MovementDateUtc, x.EvidenceReference, x.Version })
                .FirstOrDefaultAsync(ct);
            return StatusCode(StatusCodes.Status201Created, movement ?? (object)new { message = "Capital movement recorded." });
        }
        catch (DomainException ex)
        {
            return Problem(title: "Invalid capital movement.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpGet("assets")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> GetAssets(CancellationToken ct)
    {
        var items = await _db.AssetRegisters.AsNoTracking()
            .OrderBy(x => x.AssetTag)
            .Select(x => new { x.Id, x.AssetTag, x.Description, x.AcquisitionCost, x.AcquisitionDateUtc, x.IsActive, x.Version })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("assets")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public async Task<IActionResult> CreateAsset([FromBody] CreateAssetRequest request, CancellationToken ct)
    {
        try
        {
            var normalizedTag = (request.AssetTag ?? string.Empty).Trim();
            var exists = await _db.AssetRegisters.AnyAsync(x => x.AssetTag == normalizedTag, ct);
            if (exists)
                return Problem(title: "Asset conflict.", detail: $"Asset tag '{normalizedTag}' already exists.", statusCode: StatusCodes.Status409Conflict);

            var asset = new AssetRegister(Guid.NewGuid(), request.AssetTag ?? string.Empty, request.Description ?? string.Empty, request.AcquisitionCost, request.AcquisitionDateUtc == default ? DateTime.UtcNow : request.AcquisitionDateUtc);
            await _db.AssetRegisters.AddAsync(asset, ct);
            await _db.SaveChangesAsync(ct);
            return StatusCode(StatusCodes.Status201Created, new { asset.Id, asset.AssetTag, asset.Description, asset.AcquisitionCost, asset.AcquisitionDateUtc, asset.IsActive, asset.Version });
        }
        catch (DomainException ex)
        {
            return Problem(title: "Invalid asset.", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpPost("loans")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public IActionResult CreateLoan()
    {
        return Problem(title: "Loan entity not implemented.", detail: "No Loan domain entity exists in the current domain model; loan creation cannot be recorded faithfully.", statusCode: StatusCodes.Status404NotFound);
    }

    [HttpPost("deposits")]
    [Authorize(Policy = PermissionCatalog.FinancePost)]
    public IActionResult CreateDeposit()
    {
        return Problem(title: "Deposit entity not implemented.", detail: "No Deposit domain entity exists in the current domain model; deposit creation cannot be recorded faithfully.", statusCode: StatusCodes.Status404NotFound);
    }

    private string? GetIdempotencyKey()
    {
        var key = Request.Headers["Idempotency-Key"].ToString();
        return string.IsNullOrWhiteSpace(key) ? null : key;
    }

    private void SetEtag(long version)
    {
        Response.Headers.ETag = $"\"{version}\"";
    }

    private IActionResult? CheckIfMatch(long currentVersion)
    {
        var ifMatch = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrWhiteSpace(ifMatch)) return null;
        var expected = $"\"{currentVersion}\"";
        if (string.Equals(ifMatch, expected, StringComparison.Ordinal) || string.Equals(ifMatch, "*", StringComparison.Ordinal))
            return null;
        return Problem(title: "ETag mismatch.", detail: "The If-Match header does not match the current resource version.", statusCode: StatusCodes.Status412PreconditionFailed);
    }

    private static object MapJournal(JournalEntry j) => new
    {
        j.Id,
        j.ReferenceNumber,
        j.TransactionDateUtc,
        j.AccountingPeriodId,
        j.Description,
        Status = j.Status.ToString(),
        j.IdempotencyKey,
        j.ReversesJournalId,
        j.Version,
        TotalDebit = j.Lines.Sum(l => l.Debit),
        TotalCredit = j.Lines.Sum(l => l.Credit),
        Lines = j.Lines.Select(l => new { l.Id, l.AccountId, l.Debit, l.Credit, l.Narration }).ToList()
    };

    private static object MapCashDocument(CashDocument d) => new
    {
        d.Id,
        d.DocumentNumber,
        Type = d.Type.ToString(),
        Status = d.Status.ToString(),
        d.CashAccountId,
        d.CounterpartyAccountId,
        d.PartyId,
        d.Amount,
        d.CurrencyCode,
        d.TransactionDateUtc,
        d.AccountingPeriodId,
        d.Description,
        d.IdempotencyKey,
        d.Version
    };
}

public sealed record CreateCurrencyRequest(string Code, string Name, bool IsBaseCurrency, decimal ConversionRateToBase);
public sealed record CreateExchangeRateRequest(Guid CurrencyId, decimal Rate, DateTime EffectiveFromUtc);
public sealed record PartnerCapitalRequest(string Type, decimal Amount, DateTime MovementDateUtc, string? EvidenceReference);
public sealed record CreateAssetRequest(string AssetTag, string Description, decimal AcquisitionCost, DateTime AcquisitionDateUtc);

using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Trade;
using FriendPeanut.Domain.Shared;
using FriendPeanut.Domain.Trade;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Api.Controllers.Canonical;

internal static class CanonicalTradeHttp
{
    public static object Map(TradeDocument d) => new
    {
        d.Id,
        d.DocumentNumber,
        Type = d.Type.ToString(),
        Status = d.Status.ToString(),
        d.PartyId,
        d.WarehouseId,
        d.CurrencyCode,
        d.DocumentDateUtc,
        d.TotalAmount,
        d.AllocatedAmount,
        RemainingBalance = d.GetRemainingBalance(),
        d.OriginalDocumentId,
        d.Version,
        Lines = d.Lines.Select(l => new
        {
            l.Id,
            l.ItemId,
            l.Quantity,
            l.UnitPrice,
            l.LineTotal,
            l.IsReturnLine,
            l.OriginalLineItemId
        }).ToList()
    };

    public static IActionResult? EnsureType(TradeDocument doc, TradeDocumentType expected)
    {
        if (doc.Type == expected) return null;
        return new NotFoundObjectResult(new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Title = "Trade document not found.",
            Detail = $"Trade document exists but is not of type '{expected}'.",
            Status = StatusCodes.Status404NotFound
        });
    }

    public static IActionResult FromDomainException(DomainException ex, string title)
    {
        if (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            return new ConflictObjectResult(new Microsoft.AspNetCore.Mvc.ProblemDetails { Title = title, Detail = ex.Message, Status = StatusCodes.Status409Conflict });
        if (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
            return new NotFoundObjectResult(new Microsoft.AspNetCore.Mvc.ProblemDetails { Title = title, Detail = ex.Message, Status = StatusCodes.Status404NotFound });
        return new BadRequestObjectResult(new Microsoft.AspNetCore.Mvc.ProblemDetails { Title = title, Detail = ex.Message, Status = StatusCodes.Status400BadRequest });
    }
}

[ApiController]
[Authorize]
[Route("sales")]
[Route("api/v1/sales")]
public sealed class CanonicalTradeController : ControllerBase
{
    private readonly FriendPeanutDbContext _db;
    private readonly CreateTradeDocumentHandler _create;
    private readonly AddTradeLineHandler _addLine;
    private readonly ApproveTradeDocumentHandler _approve;
    private readonly PostTradeDocumentHandler _post;
    private readonly ITradeDocumentRepository _repo;

    public CanonicalTradeController(FriendPeanutDbContext db, CreateTradeDocumentHandler create, AddTradeLineHandler addLine, ApproveTradeDocumentHandler approve, PostTradeDocumentHandler post, ITradeDocumentRepository repo)
    { _db = db; _create = create; _addLine = addLine; _approve = approve; _post = post; _repo = repo; }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var items = await _db.TradeDocuments.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Type == TradeDocumentType.SalesInvoice)
            .OrderByDescending(x => x.DocumentDateUtc)
            .ToListAsync(ct);
        return Ok(items.Select(CanonicalTradeHttp.Map));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var doc = await _db.TradeDocuments.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.SalesInvoice);
        if (wrong is not null) return wrong;
        Response.Headers.ETag = $"\"{doc.Version}\"";
        return Ok(CanonicalTradeHttp.Map(doc));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> Create([FromBody] CreateTradeDocumentCommand command, CancellationToken ct)
    {
        try
        {
            var cmd = command with { Type = TradeDocumentType.SalesInvoice.ToString() };
            var result = await _create.HandleAsync(cmd, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Invalid sales document."); }
    }

    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> AddLine(Guid id, [FromBody] AddTradeLineRequest request, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.SalesInvoice);
        if (wrong is not null) return wrong;
        var pre = CheckIfMatch(doc.Version); if (pre is not null) return pre;
        try
        {
            await _addLine.HandleAsync(new AddTradeLineCommand(id, request.ItemId, request.Quantity, request.UnitPrice), ct);
            return NoContent();
        }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot add sales line."); }
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.SalesInvoice);
        if (wrong is not null) return wrong;
        var pre = CheckIfMatch(doc.Version); if (pre is not null) return pre;
        try { await _approve.HandleAsync(new ApproveTradeDocumentCommand(id), ct); return NoContent(); }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot approve sales document."); }
    }

    [HttpPost("{id:guid}/post")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> Post(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.SalesInvoice);
        if (wrong is not null) return wrong;
        var pre = CheckIfMatch(doc.Version); if (pre is not null) return pre;
        try { await _post.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot post sales document."); }
    }

    private IActionResult? CheckIfMatch(long currentVersion)
    {
        var ifMatch = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrWhiteSpace(ifMatch)) return null;
        if (string.Equals(ifMatch, $"\"{currentVersion}\"", StringComparison.Ordinal) || string.Equals(ifMatch, "*", StringComparison.Ordinal)) return null;
        return Problem(title: "ETag mismatch.", detail: "The If-Match header does not match the current resource version.", statusCode: StatusCodes.Status412PreconditionFailed);
    }
}

[ApiController]
[Authorize]
[Route("purchases")]
[Route("api/v1/purchases")]
public sealed class CanonicalPurchaseController : ControllerBase
{
    private readonly FriendPeanutDbContext _db;
    private readonly CreateTradeDocumentHandler _create;
    private readonly AddTradeLineHandler _addLine;
    private readonly ApproveTradeDocumentHandler _approve;
    private readonly PostTradeDocumentHandler _post;
    private readonly ITradeDocumentRepository _repo;

    public CanonicalPurchaseController(FriendPeanutDbContext db, CreateTradeDocumentHandler create, AddTradeLineHandler addLine, ApproveTradeDocumentHandler approve, PostTradeDocumentHandler post, ITradeDocumentRepository repo)
    { _db = db; _create = create; _addLine = addLine; _approve = approve; _post = post; _repo = repo; }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var items = await _db.TradeDocuments.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Type == TradeDocumentType.PurchaseInvoice)
            .OrderByDescending(x => x.DocumentDateUtc)
            .ToListAsync(ct);
        return Ok(items.Select(CanonicalTradeHttp.Map));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var doc = await _db.TradeDocuments.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.PurchaseInvoice);
        if (wrong is not null) return wrong;
        Response.Headers.ETag = $"\"{doc.Version}\"";
        return Ok(CanonicalTradeHttp.Map(doc));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> Create([FromBody] CreateTradeDocumentCommand command, CancellationToken ct)
    {
        try
        {
            var cmd = command with { Type = TradeDocumentType.PurchaseInvoice.ToString() };
            var result = await _create.HandleAsync(cmd, ct);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Invalid purchase document."); }
    }

    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> AddLine(Guid id, [FromBody] AddTradeLineRequest request, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.PurchaseInvoice);
        if (wrong is not null) return wrong;
        var pre = CheckIfMatch(doc.Version); if (pre is not null) return pre;
        try
        {
            await _addLine.HandleAsync(new AddTradeLineCommand(id, request.ItemId, request.Quantity, request.UnitPrice), ct);
            return NoContent();
        }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot add purchase line."); }
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.PurchaseInvoice);
        if (wrong is not null) return wrong;
        var pre = CheckIfMatch(doc.Version); if (pre is not null) return pre;
        try { await _approve.HandleAsync(new ApproveTradeDocumentCommand(id), ct); return NoContent(); }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot approve purchase document."); }
    }

    [HttpPost("{id:guid}/post")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> Post(Guid id, CancellationToken ct)
    {
        var doc = await _repo.GetByIdAsync(id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade document not found.", statusCode: StatusCodes.Status404NotFound));
        var wrong = CanonicalTradeHttp.EnsureType(doc, TradeDocumentType.PurchaseInvoice);
        if (wrong is not null) return wrong;
        var pre = CheckIfMatch(doc.Version); if (pre is not null) return pre;
        try { await _post.HandleAsync(id, ct); return NoContent(); }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot post purchase document."); }
    }

    private IActionResult? CheckIfMatch(long currentVersion)
    {
        var ifMatch = Request.Headers.IfMatch.ToString();
        if (string.IsNullOrWhiteSpace(ifMatch)) return null;
        if (string.Equals(ifMatch, $"\"{currentVersion}\"", StringComparison.Ordinal) || string.Equals(ifMatch, "*", StringComparison.Ordinal)) return null;
        return Problem(title: "ETag mismatch.", detail: "The If-Match header does not match the current resource version.", statusCode: StatusCodes.Status412PreconditionFailed);
    }
}

[ApiController]
[Authorize]
[Route("trade-returns")]
[Route("api/v1/trade-returns")]
public sealed class CanonicalTradeReturnsController : ControllerBase
{
    private readonly FriendPeanutDbContext _db;
    private readonly ProcessTradeReturnHandler _processReturn;
    private readonly ITradeDocumentRepository _repo;

    public CanonicalTradeReturnsController(FriendPeanutDbContext db, ProcessTradeReturnHandler processReturn, ITradeDocumentRepository repo)
    { _db = db; _processReturn = processReturn; _repo = repo; }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> List([FromQuery] string? type, CancellationToken ct)
    {
        var query = _db.TradeDocuments.AsNoTracking().Include(x => x.Lines)
            .Where(x => x.Type == TradeDocumentType.SalesReturn || x.Type == TradeDocumentType.PurchaseReturn);
        if (!string.IsNullOrWhiteSpace(type))
        {
            if (!Enum.TryParse<TradeDocumentType>(type, true, out var parsed) || (parsed != TradeDocumentType.SalesReturn && parsed != TradeDocumentType.PurchaseReturn))
                return BadRequest(Problem(title: "Invalid return type.", detail: "Type must be SalesReturn or PurchaseReturn.", statusCode: StatusCodes.Status400BadRequest));
            query = query.Where(x => x.Type == parsed);
        }
        var items = await query.OrderByDescending(x => x.DocumentDateUtc).ToListAsync(ct);
        return Ok(items.Select(CanonicalTradeHttp.Map));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var doc = await _db.TradeDocuments.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (doc is null) return NotFound(Problem(title: "Trade return not found.", statusCode: StatusCodes.Status404NotFound));
        if (doc.Type != TradeDocumentType.SalesReturn && doc.Type != TradeDocumentType.PurchaseReturn)
            return NotFound(Problem(title: "Trade return not found.", detail: "Trade document exists but is not a return document.", statusCode: StatusCodes.Status404NotFound));
        Response.Headers.ETag = $"\"{doc.Version}\"";
        return Ok(CanonicalTradeHttp.Map(doc));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public async Task<IActionResult> ProcessReturn([FromBody] ProcessTradeReturnCommand command, CancellationToken ct)
    {
        // Only return types are handled by this handler; it validates original is posted and creates return doc of matching return type.
        try
        {
            var original = await _repo.GetByIdAsync(command.OriginalTradeDocumentId, ct);
            if (original is null) return NotFound(Problem(title: "Original trade document not found.", statusCode: StatusCodes.Status404NotFound));
            if (original.Type != TradeDocumentType.SalesInvoice && original.Type != TradeDocumentType.PurchaseInvoice)
                return BadRequest(Problem(title: "Invalid original document.", detail: "Returns can only be created from SalesInvoice or PurchaseInvoice documents.", statusCode: StatusCodes.Status400BadRequest));

            await _processReturn.HandleAsync(command, ct);

            var created = await _db.TradeDocuments.AsNoTracking().Include(x => x.Lines)
                .Where(x => x.OriginalDocumentId == command.OriginalTradeDocumentId
                    && (x.Type == TradeDocumentType.SalesReturn || x.Type == TradeDocumentType.PurchaseReturn))
                .OrderByDescending(x => x.DocumentDateUtc)
                .FirstOrDefaultAsync(ct);
            if (created is null) return StatusCode(StatusCodes.Status201Created, new { message = "Return processed." });
            return StatusCode(StatusCodes.Status201Created, CanonicalTradeHttp.Map(created));
        }
        catch (DomainException ex) { return CanonicalTradeHttp.FromDomainException(ex, "Cannot process trade return."); }
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public IActionResult Approve(Guid id)
    {
        // Return documents created by ProcessTradeReturnHandler are already submitted/approved/posted. No separate approve handler exists for returns.
        return Conflict(Problem(title: "Return approval not applicable.", detail: "Trade returns are processed as posted documents by ProcessTradeReturnHandler; separate approve is not supported.", statusCode: StatusCodes.Status409Conflict));
    }

    [HttpPost("{id:guid}/post")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public IActionResult Post(Guid id)
    {
        return Conflict(Problem(title: "Return post not applicable.", detail: "Trade returns are processed as posted documents by ProcessTradeReturnHandler; separate post is not supported.", statusCode: StatusCodes.Status409Conflict));
    }

    [HttpPost("{id:guid}/lines")]
    [Authorize(Policy = PermissionCatalog.TradeApprove)]
    public IActionResult AddLine(Guid id)
    {
        return Conflict(Problem(title: "Return line mutation not supported.", detail: "Trade return lines are created by ProcessTradeReturnHandler; direct line addition is not supported.", statusCode: StatusCodes.Status409Conflict));
    }
}

public sealed record AddTradeLineRequest(Guid ItemId, decimal Quantity, decimal UnitPrice);

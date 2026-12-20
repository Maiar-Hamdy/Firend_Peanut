using FriendPeanut.Application.Authorization;
﻿using FriendPeanut.Domain.MasterData;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Agricultural Warehouse read API (AGR-01).
/// Per INV-09 (modification 22 / Red Line #5), baseline warehouse transfers are
/// cancelled and superseded; transfer reintroduction is tracked separately as ADD-03.
/// </summary>
[ApiController]
[Route("api/v1/agriculture/warehouses")]
[Authorize(Policy = PermissionCatalog.AgricultureManage)]
public sealed class AgriculturalWarehouseController(FriendPeanutDbContext context) : ControllerBase
{
    public sealed record AgriculturalWarehouseDto(Guid Id, string Code, string Name);

    [HttpGet]
    public async Task<IActionResult> GetAgriculturalWarehouses(CancellationToken ct)
    {
        var warehouses = await context.Set<Warehouse>()
            .AsNoTracking()
            .Where(w => w.Code.StartsWith("WH-AW"))
            .OrderBy(w => w.Code)
            .Select(w => new AgriculturalWarehouseDto(w.Id, w.Code, w.NameAr))
            .ToListAsync(ct);

        return Ok(warehouses);
    }

    /// <summary>
    /// Cancelled baseline endpoint (INV-09 / AT-INV-09). Always responds 410 Gone
    /// so no transfer mutates stock silently in the baseline release.
    /// </summary>
    [HttpPost("transfer")]
    public IActionResult TransferCancelled()
    {
        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = StatusCodes.Status410Gone,
            Title = "Endpoint Cancelled in Baseline",
            Detail = "Warehouse transfers were cancelled in baseline modification 22 (INV-09). Reintroduction is tracked separately as ADD-03.",
            Type = "urn:friendpeanut:problem:transfer-cancelled-baseline"
        };
        problem.Extensions["code"] = "TRANSFER_CANCELLED_BASELINE";
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return StatusCode(StatusCodes.Status410Gone, problem);
    }
}

using FriendPeanut.Application.Features.Reports;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly RequestExportHandler _handler;
    public ReportsController(RequestExportHandler handler) { _handler = handler; }

    [HttpPost("export")]
    [ProducesResponseType(typeof(ExportJobDto), 202)]
    public async Task<IActionResult> RequestExportAsync([FromBody] RequestExportCommand cmd, CancellationToken ct)
    {
        var result = await _handler.HandleAsync(cmd, ct);
        return Accepted(result);
    }
}

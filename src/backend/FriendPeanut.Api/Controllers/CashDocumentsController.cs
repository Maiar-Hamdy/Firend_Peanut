using FriendPeanut.Application.Features.Finance.CashDocuments;
using FriendPeanut.Domain.Shared;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class CashDocumentsController : ControllerBase
{
    private readonly CreateCashDocumentHandler _handler;

    public CashDocumentsController(CreateCashDocumentHandler handler)
    {
        _handler = handler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(CashDocumentDto), 201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateCashDocumentCommand command, CancellationToken ct)
    {
        try
        {
            var result = await _handler.HandleAsync(command, ct);
            return Ok(result);
        }
        catch (DomainException ex)
        {
            return Problem(detail: ex.Message, statusCode: 400, type: "urn:friendpeanut:problem:cash-validation");
        }
    }
}

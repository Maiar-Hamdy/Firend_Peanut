using System;
using System.Threading.Tasks;
using FriendPeanut.Application.Features.Inventory.CreateStockDocument;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.WebApi.Controllers
{
    [ApiController]
    [Route("api/v1/stock-documents")]
    [Authorize]
    public class StockDocumentsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public StockDocumentsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        [ProducesResponseType(201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(409)]
        public async Task<IActionResult> CreateStockDocument([FromBody] CreateStockDocumentCommand command, CancellationToken cancellationToken)
        {
            var id = await _mediator.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetStockDocument), new { id }, id);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public IActionResult GetStockDocument(Guid id)
        {
            return Ok(new { Id = id, Status = "Draft" });
        }
    }
}

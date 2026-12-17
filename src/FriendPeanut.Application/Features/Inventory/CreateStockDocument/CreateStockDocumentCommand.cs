using System;
using MediatR;

namespace FriendPeanut.Application.Features.Inventory.CreateStockDocument
{
    public class CreateStockDocumentCommand : IRequest<Guid>
    {
        public string DocumentType { get; set; } = string.Empty;
        public DateTime DocumentDate { get; set; }
        public Guid WarehouseId { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using FriendPeanut.Domain.Entities;

namespace FriendPeanut.Application.Features.Inventory.CreateStockDocument
{
    public class CreateStockDocumentHandler : IRequestHandler<CreateStockDocumentCommand, Guid>
    {
        private readonly IApplicationDbContext _context;
        // private readonly IIdempotencyService _idempotencyService; // TODO: Coordinate with Emad

        public CreateStockDocumentHandler(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Guid> Handle(CreateStockDocumentCommand request, CancellationToken cancellationToken)
        {
            // TODO: Verify IdempotencyKey uniqueness via _idempotencyService
            // TODO: Verify WarehouseId exists and is active
            
            var newDoc = new StockDocument(
                Guid.NewGuid(),
                "DOC-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper(),
                request.DocumentType,
                request.DocumentDate,
                request.WarehouseId,
                request.IdempotencyKey
            );

            _context.StockDocuments.Add(newDoc);
            await _context.SaveChangesAsync(cancellationToken);

            return newDoc.Id;
        }
    }
}

using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application.Features.Inventory.CreateStockDocument
{
    public class CreateStockDocumentHandler : ICommandHandler<CreateStockDocumentCommand, Guid>
    {
        private readonly IApplicationDbContext _context;

        public CreateStockDocumentHandler(IApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<Guid> HandleAsync(CreateStockDocumentCommand request, CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            
            if (request.CostCenterId == Guid.Empty)
            {
                throw new InvalidOperationException("CostCenterId is required and cannot be empty.");
            }
            if (request.CreatedByUserId == Guid.Empty)
            {
                throw new InvalidOperationException("CreatedByUserId is required for audit purposes.");
            }

            var documentType = (StockDocumentType)Enum.Parse(typeof(StockDocumentType), request.DocumentType, true);
            
            var newDoc = new StockDocument(
                Guid.NewGuid(),
                documentType,
                request.CostCenterId,
                "CostCenter",
                request.WarehouseId,
                DateOnly.FromDateTime(request.DocumentDate)
            );

            _context.StockDocuments.Add(newDoc);
            await _context.SaveChangesAsync(cancellationToken);
            
            return newDoc.Id;
        }
    }
}

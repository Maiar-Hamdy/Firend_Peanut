using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// AGR-01: Agricultural Warehouse Operations API
    /// Restricts operations to agricultural warehouses only (WH-AW-*)
    /// </summary>
    [ApiController]
    [Route("api/v1/agriculture/warehouses")]
    [Authorize]
    public class AgriculturalWarehouseController : ControllerBase
    {
        private readonly FriendPeanutDbContext _context;
        private readonly IStockRepository _stockRepo;
        private readonly IUnitOfWork _uow;
        private readonly IAtomicPostingKernel _atomicKernel;

        public AgriculturalWarehouseController(
            FriendPeanutDbContext context,
            IStockRepository stockRepo,
            IUnitOfWork uow,
            IAtomicPostingKernel atomicKernel)
        {
            _context = context;
            _stockRepo = stockRepo;
            _uow = uow;
            _atomicKernel = atomicKernel;
        }

        // AGR-01: List only agricultural warehouses
        [HttpGet]
        public async Task<IActionResult> GetAgriculturalWarehouses(CancellationToken ct)
        {
            var warehouses = await _context.Set<Warehouse>()
                .Where(w => w.Code.StartsWith("WH-AW"))
                .OrderBy(w => w.Code)
                .ToListAsync(ct);
            return Ok(warehouses);
        }

        // AGR-01: Transfer between agricultural warehouses
        [HttpPost("transfer")]
        public async Task<IActionResult> Transfer([FromBody] AgriTransferRequest request, CancellationToken ct)
        {
            // Validate both warehouses are agricultural
            var source = await _context.Set<Warehouse>().FirstOrDefaultAsync(w => w.Id == request.SourceWarehouseId, ct);
            var target = await _context.Set<Warehouse>().FirstOrDefaultAsync(w => w.Id == request.TargetWarehouseId, ct);

            if (source == null || target == null) return NotFound("المخزن غير موجود");
            if (!source.Code.StartsWith("WH-AW") || !target.Code.StartsWith("WH-AW"))
                throw new DomainException("AGR-01: التحويل مسموح فقط بين المخازن الزراعية");
            if (request.Quantity <= 0) throw new DomainException("AGR-01: الكمية يجب أن تكون أكبر من صفر");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                // Issue from source
                var issueDoc = new StockDocument(
                    Guid.NewGuid(), StockDocumentType.Issue, Guid.Empty,
                    "AGRI-TRANSFER-OUT", request.SourceWarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow));
                issueDoc.Lines.Add(new StockDocumentLine(issueDoc.Id, request.ItemId, request.Quantity));
                await _stockRepo.AddAsync(issueDoc, ct);
                await _atomicKernel.PostDocumentAsync(issueDoc.Id, ct);

                // Receipt to target
                var receiptDoc = new StockDocument(
                    Guid.NewGuid(), StockDocumentType.Receipt, issueDoc.Id,
                    "AGRI-TRANSFER-IN", request.TargetWarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow));
                receiptDoc.Lines.Add(new StockDocumentLine(receiptDoc.Id, request.ItemId, request.Quantity));
                await _stockRepo.AddAsync(receiptDoc, ct);
                await _atomicKernel.PostDocumentAsync(receiptDoc.Id, ct);

                await _uow.SaveChangesAsync(ct);
                await _uow.CommitTransactionAsync(ct);

                return Ok(new { issueDocId = issueDoc.Id, receiptDocId = receiptDoc.Id, status = "Transferred" });
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }

    public record AgriTransferRequest(
        Guid SourceWarehouseId,
        Guid TargetWarehouseId,
        Guid ItemId,
        decimal Quantity);
}

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;

namespace FriendPeanut.Api.Controllers
{
    /// <summary>
    /// AGR-05: Stage Inputs API - Records inputs to agricultural stages
    /// Uses AtomicPostingKernel for safe stock deduction
    /// </summary>
    [ApiController]
    [Route("api/v1/agriculture/stage-inputs")]
    [Authorize]
    public class StageInputsController : ControllerBase
    {
        private readonly IStockRepository _stockRepo;
        private readonly IUnitOfWork _uow;
        private readonly IAtomicPostingKernel _atomicKernel;

        public StageInputsController(
            IStockRepository stockRepo,
            IUnitOfWork uow,
            IAtomicPostingKernel atomicKernel)
        {
            _stockRepo = stockRepo;
            _uow = uow;
            _atomicKernel = atomicKernel;
        }

        [HttpPost]
        public async Task<IActionResult> RecordInput([FromBody] StageInputRequest request, CancellationToken ct)
        {
            // AGR-05: Zero-Trust validation
            if (request.StageId == Guid.Empty) throw new DomainException("AGR-05: معرف المرحلة مطلوب");
            if (request.WarehouseId == Guid.Empty) throw new DomainException("AGR-05: معرف المخزن مطلوب");
            if (request.ItemId == Guid.Empty) throw new DomainException("AGR-05: معرف الصنف مطلوب");
            if (request.Quantity <= 0) throw new DomainException("AGR-05: الكمية يجب أن تكون أكبر من صفر");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                var doc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Issue,
                    request.StageId,
                    "STAGE-INPUT",
                    request.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );
                doc.Lines.Add(new StockDocumentLine(doc.Id, request.ItemId, request.Quantity));

                await _stockRepo.AddAsync(doc, ct);
                await _uow.SaveChangesAsync(ct);

                // AGR-05: Atomic Posting - updates Ledger AND Balance
                await _atomicKernel.PostDocumentAsync(doc.Id, ct);

                await _uow.CommitTransactionAsync(ct);
                return Created("", new { id = doc.Id, status = "Posted" });
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }

    public record StageInputRequest(
        Guid StageId,
        Guid WarehouseId,
        Guid ItemId,
        decimal Quantity,
        string? LotNumber);
}

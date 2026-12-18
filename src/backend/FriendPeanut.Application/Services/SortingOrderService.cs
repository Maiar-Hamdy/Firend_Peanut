using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    // =========================================================================
    // F1-01: Create Sorting Production Order
    // =========================================================================
    public record SortingOrderRequest(
        Guid RunDefinitionId,
        Guid WarehouseId,
        Guid CostCenterId,
        List<SortingInputLine> Inputs,
        List<SortingOutputLine> Outputs);
    public record SortingInputLine(Guid ItemId, decimal Quantity, string LotNumber);
    public record SortingOutputLine(Guid ItemId, decimal Quantity, string LotNumber);

    public interface ISortingOrderService
    {
        Task<Guid> CreateOrderAsync(SortingOrderRequest request, CancellationToken ct);
        Task PostOrderAsync(Guid orderId, CancellationToken ct);
    }

    public class SortingOrderService : ISortingOrderService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IProductionRepository _prodRepo;
        private readonly IUnitOfWork _uow;

        public SortingOrderService(IStockRepository stockRepo, IProductionRepository prodRepo, IUnitOfWork uow)
        {
            _stockRepo = stockRepo;
            _prodRepo = prodRepo;
            _uow = uow;
        }

        public async Task<Guid> CreateOrderAsync(SortingOrderRequest request, CancellationToken ct)
        {
            var run = await _prodRepo.GetRunDefinitionAsync(request.RunDefinitionId, ct)
                ?? throw new NotFoundException("تعريف التشغيلة غير موجود");

            if (run.FactoryType != "F1")
                throw new DomainException("هذه الخدمة خاصة بفرز المصنع الأول فقط");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                // F1-02: Create Issue document for raw material inputs
                var issueDoc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Issue,
                    Guid.Empty,
                    "SORTING-INPUT",
                    request.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );
                foreach (var input in request.Inputs)
                {
                    // F1-02: Verify stock availability
                    var balance = await _stockRepo.GetBalanceAsync(input.ItemId, request.WarehouseId, input.LotNumber, ct);
                    if (balance < input.Quantity)
                        throw new DomainException($"الرصيد غير كافٍ للصنف {input.ItemId}. المتاح: {balance}, المطلوب: {input.Quantity}");

                    issueDoc.Lines.Add(new StockDocumentLine(issueDoc.Id, input.ItemId, input.Quantity));
                }
                await _stockRepo.AddAsync(issueDoc, ct);

                // F1-03: Create Receipt document for multiple outputs
                var receiptDoc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Receipt,
                    issueDoc.Id,
                    "SORTING-OUTPUT",
                    request.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );
                foreach (var output in request.Outputs)
                {
                    receiptDoc.Lines.Add(new StockDocumentLine(receiptDoc.Id, output.ItemId, output.Quantity));
                }
                await _stockRepo.AddAsync(receiptDoc, ct);

                // F1-04: Reconciliation - Calculate waste
                var totalInput = request.Inputs.Sum(i => i.Quantity);
                var totalOutput = request.Outputs.Sum(o => o.Quantity);
                var waste = totalInput - totalOutput;

                if (waste < 0)
                    throw new DomainException("إجمالي المخرجات لا يمكن أن يتجاوز إجمالي المدخلات");

                // F1-03, F1-05: Record waste if any
                if (waste > 0 && run.WasteItemId.HasValue)
                {
                    var wasteDoc = new StockDocument(
                        Guid.NewGuid(),
                        StockDocumentType.Receipt,
                        issueDoc.Id,
                        "SORTING-WASTE-MZ012",
                        request.WarehouseId,
                        DateOnly.FromDateTime(DateTime.UtcNow)
                    );
                    wasteDoc.Lines.Add(new StockDocumentLine(wasteDoc.Id, run.WasteItemId.Value, waste));
                    await _stockRepo.AddAsync(wasteDoc, ct);
                }

                await _uow.SaveChangesAsync(ct);
                await _uow.CommitTransactionAsync(ct);

                return receiptDoc.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }

        // F1-07: Atomic Sorting Production Posting
        public async Task PostOrderAsync(Guid orderId, CancellationToken ct)
        {
            // Uses the AtomicPostingKernel for transactional posting
            // This ensures Ledger entries, balance updates, and idempotency
            var kernel = new AtomicPostingKernel(_stockRepo, _uow);
            await kernel.PostDocumentAsync(orderId, ct);
        }
    }
}

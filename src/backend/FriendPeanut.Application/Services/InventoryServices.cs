using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;

namespace FriendPeanut.Application.Services
{
    // =========================================================================
    // INV-09: Purchase and Sales Returns (WITH ATOMIC POSTING)
    // =========================================================================
    public record ReturnRequest(Guid OriginalDocumentId, List<ReturnLineRequest> Lines, string Reason);
    public record ReturnLineRequest(Guid ItemId, decimal Quantity, string LotNumber);

    public interface IReturnService
    {
        Task<Guid> CreateReturnAsync(string returnType, ReturnRequest request, CancellationToken ct);
    }

    public class ReturnService : IReturnService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IAtomicPostingKernel _atomicKernel;
        private readonly IUnitOfWork _uow;

        public ReturnService(IStockRepository stockRepo, IAtomicPostingKernel atomicKernel, IUnitOfWork uow)
        {
            _stockRepo = stockRepo;
            _atomicKernel = atomicKernel;
            _uow = uow;
        }

        public async Task<Guid> CreateReturnAsync(string returnType, ReturnRequest request, CancellationToken ct)
        {
            var original = await _stockRepo.GetByIdWithLinesAsync(request.OriginalDocumentId, ct)
                ?? throw new NotFoundException("المستند الأصلي غير موجود");

            if (original.Status != DocumentStatus.Posted)
                throw new DomainException("لا يمكن إرجاع مستند غير معتمد");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                var returnDoc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Receipt,
                    request.OriginalDocumentId,
                    $"RETURN-{returnType.ToUpper()}",
                    original.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );

                foreach (var line in request.Lines)
                {
                    var originalLine = original.Lines.FirstOrDefault(l => l.ItemId == line.ItemId);
                    if (originalLine == null)
                        throw new DomainException("الصنف غير موجود في المستند الأصلي");
                    if (line.Quantity > originalLine.Quantity)
                        throw new DomainException("الكمية المرتجعة تتجاوز الكمية الأصلية");

                    returnDoc.Lines.Add(new StockDocumentLine(returnDoc.Id, line.ItemId, line.Quantity));
                }

                await _stockRepo.AddAsync(returnDoc, ct);
                await _uow.SaveChangesAsync(ct);
                
                // INV-09: استدعاء Atomic Kernel لتحديث Ledger والأرصدة فعلياً
                await _atomicKernel.PostDocumentAsync(returnDoc.Id, ct);
                
                await _uow.CommitTransactionAsync(ct);
                return returnDoc.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }

    // =========================================================================
    // INV-10: Physical Stock Count
    // =========================================================================
    public record StockCountRequest(Guid WarehouseId, List<StockCountLineRequest> Lines);
    public record StockCountLineRequest(Guid ItemId, string LotNumber, decimal BookQuantity, decimal ActualQuantity);

    public interface IStockCountService
    {
        Task<Guid> CreateCountAsync(StockCountRequest request, CancellationToken ct);
        Task<Guid> FinalizeCountAsync(Guid countId, CancellationToken ct);
    }

    public class StockCountService : IStockCountService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IUnitOfWork _uow;

        public StockCountService(IStockRepository stockRepo, IUnitOfWork uow)
        {
            _stockRepo = stockRepo;
            _uow = uow;
        }

        public async Task<Guid> CreateCountAsync(StockCountRequest request, CancellationToken ct)
        {
            var countDoc = new StockDocument(
                Guid.NewGuid(),
                StockDocumentType.Receipt,
                Guid.Empty,
                "STOCK-COUNT",
                request.WarehouseId,
                DateOnly.FromDateTime(DateTime.UtcNow)
            );

            foreach (var line in request.Lines)
            {
                var docLine = new StockDocumentLine(countDoc.Id, line.ItemId, line.ActualQuantity);
                docLine.SetCountQuantities(line.ActualQuantity, line.BookQuantity);
                countDoc.Lines.Add(docLine);
            }

            await _stockRepo.AddAsync(countDoc, ct);
            await _uow.SaveChangesAsync(ct);
            return countDoc.Id;
        }

        public async Task<Guid> FinalizeCountAsync(Guid countId, CancellationToken ct)
        {
            var count = await _stockRepo.GetByIdWithLinesAsync(countId, ct)
                ?? throw new NotFoundException("مستند الجرد غير موجود");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                foreach (var line in count.Lines)
                {
                    var variance = line.GetVariance();
                    if (variance != 0)
                    {
                        var docType = variance > 0 ? StockDocumentType.Receipt : StockDocumentType.Issue;
                        var adjDoc = new StockDocument(
                            Guid.NewGuid(),
                            docType,
                            countId,
                            "COUNT-ADJUSTMENT",
                            count.WarehouseId,
                            DateOnly.FromDateTime(DateTime.UtcNow)
                        );
                        adjDoc.Lines.Add(new StockDocumentLine(adjDoc.Id, line.ItemId, Math.Abs(variance)));
                        await _stockRepo.AddAsync(adjDoc, ct);
                    }
                }

                await _uow.SaveChangesAsync(ct);
                await _uow.CommitTransactionAsync(ct);
                return countId;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }

    // =========================================================================
    // INV-11: Stock Adjustments
    // =========================================================================
    public record AdjustmentRequest(Guid WarehouseId, Guid ItemId, decimal Quantity, string Reason, string LotNumber);

    public interface IAdjustmentService
    {
        Task<Guid> CreateAdjustmentAsync(AdjustmentRequest request, CancellationToken ct);
    }

    public class AdjustmentService : IAdjustmentService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IUnitOfWork _uow;

        public AdjustmentService(IStockRepository stockRepo, IUnitOfWork uow)
        {
            _stockRepo = stockRepo;
            _uow = uow;
        }

        public async Task<Guid> CreateAdjustmentAsync(AdjustmentRequest request, CancellationToken ct)
        {
            if (request.WarehouseId == Guid.Empty) throw new DomainException("معرف المخزن غير صالح");
            if (request.Quantity == 0) throw new DomainException("الكمية لا يمكن أن تكون صفراً");
            if (string.IsNullOrWhiteSpace(request.Reason)) throw new DomainException("سبب التسوية مطلوب");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                var docType = request.Quantity > 0 ? StockDocumentType.Receipt : StockDocumentType.Issue;
                var adjDoc = new StockDocument(
                    Guid.NewGuid(),
                    docType,
                    Guid.Empty,
                    $"ADJUSTMENT-{request.Reason}",
                    request.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );
                adjDoc.Lines.Add(new StockDocumentLine(adjDoc.Id, request.ItemId, Math.Abs(request.Quantity)));

                await _stockRepo.AddAsync(adjDoc, ct);
                await _uow.SaveChangesAsync(ct);
                await _uow.CommitTransactionAsync(ct);

                return adjDoc.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }

    // =========================================================================
    // INV-13: Reverse Posted Stock Documents (WITH ATOMIC POSTING)
    // =========================================================================
    public interface IReversalService
    {
        Task<Guid> ReverseDocumentAsync(Guid documentId, string reason, CancellationToken ct);
    }

    public class ReversalService : IReversalService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IAtomicPostingKernel _atomicKernel;
        private readonly IUnitOfWork _uow;

        public ReversalService(IStockRepository stockRepo, IAtomicPostingKernel atomicKernel, IUnitOfWork uow)
        {
            _stockRepo = stockRepo;
            _atomicKernel = atomicKernel;
            _uow = uow;
        }

        public async Task<Guid> ReverseDocumentAsync(Guid documentId, string reason, CancellationToken ct)
        {
            var original = await _stockRepo.GetByIdWithLinesAsync(documentId, ct)
                ?? throw new NotFoundException("المستند غير موجود");

            if (original.Status != DocumentStatus.Posted)
                throw new DomainException("لا يمكن عكس مستند غير معتمد");

            if (await _stockRepo.HasReversalAsync(documentId, ct))
                throw new DomainException("هذا المستند تم عكسه بالفعل");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                var reversalDoc = new StockDocument(
                    Guid.NewGuid(),
                    StockDocumentType.Receipt,
                    documentId,
                    $"REVERSAL-{reason}",
                    original.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );

                foreach (var line in original.Lines)
                {
                    reversalDoc.Lines.Add(new StockDocumentLine(reversalDoc.Id, line.ItemId, -line.Quantity));
                }

                await _stockRepo.AddAsync(reversalDoc, ct);
                await _uow.SaveChangesAsync(ct);

                // INV-13: استدعاء Atomic Kernel لتحديث Ledger و Balance
                await _atomicKernel.PostDocumentAsync(reversalDoc.Id, ct);

                await _uow.CommitTransactionAsync(ct);
                return reversalDoc.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Repositories;

namespace FriendPeanut.Application.Services
{
    /// <summary>
    /// INV-02, INV-03, INV-07: Atomic Posting Kernel
    /// Ensures document status update and immutable ledger entries commit in one transaction.
    /// </summary>
    public interface IAtomicPostingKernel
    {
        Task PostDocumentAsync(Guid documentId, CancellationToken ct);
        Task PostDocumentAsync(Guid documentId, Guid postedBy = default, CancellationToken ct = default);
        Task ReverseDocumentAsync(Guid documentId, Guid reversedBy = default, string reason = "Reversal", CancellationToken ct = default);
    }

    public class AtomicPostingKernel : IAtomicPostingKernel
    {
        private readonly IStockRepository _stockRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AtomicPostingKernel(IStockRepository stockRepository, IUnitOfWork unitOfWork)
        {
            _stockRepository = stockRepository ?? throw new ArgumentNullException(nameof(stockRepository));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public Task PostDocumentAsync(Guid documentId, CancellationToken ct)
            => PostDocumentAsync(documentId, Guid.Empty, ct);

        public async Task PostDocumentAsync(Guid documentId, Guid postedBy = default, CancellationToken ct = default)
        {
            // Join an ambient transaction (e.g. manufacturing/trade handlers) instead of nesting one.
            var ownsTransaction = !_unitOfWork.HasActiveTransaction;
            if (ownsTransaction) await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                var document = await _stockRepository.GetByIdWithLinesAsync(documentId, ct)
                    ?? throw new NotFoundException($"مستند المخزون {documentId} غير موجود");

                // RED LINE: Only approved documents can be posted
                if (document.Status != DocumentStatus.Approved)
                    throw new DomainException("لا يمكن Posting مستند غير موافق عليه");

                if (document.Lines == null || document.Lines.Count == 0)
                    throw new DomainException("لا يمكن Posting مستند بدون بنود");

                await LockKeysAsync(document, ct);

                // Track running balance per (ItemId, WarehouseId, Lot) within the document
                // so multiple lines for the same item cannot oversell against a stale balance.
                var runningBalances = new Dictionary<(Guid ItemId, Guid WarehouseId, string Lot), decimal>();

                foreach (var line in document.Lines)
                {
                    if (line.Quantity <= 0)
                        throw new DomainException("كمية البند يجب أن تكون أكبر من صفر");

                    var lot = LotOf(line);
                    var key = (line.ItemId, document.WarehouseId, lot);
                    if (!runningBalances.TryGetValue(key, out var currentBalance))
                    {
                        currentBalance = await _stockRepository.GetBalanceAsync(
                            line.ItemId, document.WarehouseId, lot, ct);
                    }

                    var delta = CalculateDelta(document.DocumentType, line.Quantity);

                    // RED LINE: Cannot issue or transfer more than available
                    if ((document.DocumentType == StockDocumentType.Issue ||
                         document.DocumentType == StockDocumentType.Transfer) &&
                        currentBalance + delta < 0)
                    {
                        throw new DomainException(
                            $"رصيد غير كافٍ. المتاح: {currentBalance}, المطلوب: {Math.Abs(delta)}");
                    }

                    var newBalance = currentBalance + delta;
                    runningBalances[key] = newBalance;

                    // INV-07: Create immutable append-only ledger entry
                    var ledgerEntry = new StockLedgerEntry(
                        document.Id,
                        line.ItemId,
                        document.WarehouseId,
                        lot,
                        delta,
                        newBalance,
                        document.DocumentType.ToString(),
                        $"ITEM-{line.ItemId}",
                        $"WH-{document.WarehouseId}",
                        null);

                    await _stockRepository.AddLedgerEntryAsync(ledgerEntry, ct);
                }

                document.Status = DocumentStatus.Posted;
                await _stockRepository.UpdateAsync(document, ct);

                await _unitOfWork.SaveChangesAsync(ct);
                if (ownsTransaction) await _unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                if (ownsTransaction) await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }
        }

        public async Task ReverseDocumentAsync(Guid documentId, Guid reversedBy = default, string reason = "Reversal", CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException("سبب الإلغاء مطلوب");

            // Join an ambient transaction (e.g. manufacturing/trade handlers) instead of nesting one.
            var ownsTransaction = !_unitOfWork.HasActiveTransaction;
            if (ownsTransaction) await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                var document = await _stockRepository.GetByIdWithLinesAsync(documentId, ct)
                    ?? throw new NotFoundException($"مستند المخزون {documentId} غير موجود");

                // RED LINE: Only posted documents can be reversed
                if (document.Status != DocumentStatus.Posted)
                    throw new DomainException("لا يمكن عكس مستند غير منشور");

                if (await _stockRepository.HasReversalAsync(documentId, ct))
                    throw new DomainException("هذا المستند تم عكسه مسبقاً");

                await LockKeysAsync(document, ct);

                var runningBalances = new Dictionary<(Guid ItemId, Guid WarehouseId, string Lot), decimal>();

                foreach (var line in document.Lines)
                {
                    var lot = LotOf(line);
                    var key = (line.ItemId, document.WarehouseId, lot);
                    if (!runningBalances.TryGetValue(key, out var currentBalance))
                    {
                        currentBalance = await _stockRepository.GetBalanceAsync(
                            line.ItemId, document.WarehouseId, lot, ct);
                    }

                    var originalDelta = CalculateDelta(document.DocumentType, line.Quantity);
                    var reversalDelta = -originalDelta;
                    var newBalance = currentBalance + reversalDelta;
                    runningBalances[key] = newBalance;

                    var reversalEntry = new StockLedgerEntry(
                        document.Id,
                        line.ItemId,
                        document.WarehouseId,
                        lot,
                        reversalDelta,
                        newBalance,
                        $"REVERSAL-{document.DocumentType}",
                        $"ITEM-{line.ItemId}",
                        $"WH-{document.WarehouseId}",
                        document.Id);

                    await _stockRepository.AddLedgerEntryAsync(reversalEntry, ct);
                }

                document.Status = DocumentStatus.Cancelled;
                await _stockRepository.UpdateAsync(document, ct);

                await _unitOfWork.SaveChangesAsync(ct);
                if (ownsTransaction) await _unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                if (ownsTransaction) await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }
        }

        private static string LotOf(StockDocumentLine line) =>
            string.IsNullOrWhiteSpace(line.LotNumber) ? StockDocumentLine.DefaultLotNumber : line.LotNumber;

        /// <summary>T-11: lock every affected item/warehouse/lot key in one canonical order before reading balances.</summary>
        private Task LockKeysAsync(StockDocument document, CancellationToken ct)
        {
            var keys = document.Lines
                .Select(line => (line.ItemId, document.WarehouseId, LotOf(line)))
                .Distinct()
                .OrderBy(key => key.ItemId)
                .ThenBy(key => key.WarehouseId)
                .ThenBy(key => key.Item3, StringComparer.Ordinal)
                .ToList();
            return _stockRepository.LockStockKeysAsync(keys, ct);
        }

        private static decimal CalculateDelta(StockDocumentType documentType, decimal quantity)
        {
            return documentType switch
            {
                StockDocumentType.Receipt => Math.Abs(quantity),
                StockDocumentType.Issue => -Math.Abs(quantity),
                StockDocumentType.Transfer => -Math.Abs(quantity),
                _ => throw new DomainException($"نوع مستند غير معروف: {documentType}")
            };
        }
    }
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    /// <summary>
    /// INV-02, INV-03, INV-07: Atomic Posting Kernel
    /// يضمن أن تحديث المستند وإنشاء Ledger يتم في Transaction واحد
    /// 
    /// RED LINES ENFORCED:
    /// - No direct balance modification (only via this kernel)
    /// - No accepting issue > available (even if receipt exists in same operation)
    /// - No modifying/deleting posted history (only linked reversal)
    /// - Decimal precision preserved (0.750 L stays 0.750 L)
    /// </summary>
    public interface IAtomicPostingKernel
    {
                /// <summary>
        /// Backward-compatible overload for existing service calls.
        /// Delegates to the full signature with postedBy = Guid.Empty.
        /// </summary>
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
        
                /// <summary>
        /// Backward-compatible overload for existing service calls.
        /// Delegates to the full signature with postedBy = Guid.Empty.
        /// </summary>
        public Task PostDocumentAsync(Guid documentId, CancellationToken ct)
        {
            return PostDocumentAsync(documentId, Guid.Empty, ct);
        }
        
        /// <summary>
        /// Full signature with postedBy for audit trail.
        /// </summary>
        
        public async Task PostDocumentAsync(Guid documentId, Guid postedBy = default, CancellationToken ct = default)
        {
            await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                var document = await _stockRepository.GetByIdWithLinesAsync(documentId, ct)
                    ?? throw new NotFoundException($"مستند المخزون {documentId} غير موجود");
                
                // RED LINE: Only approved documents can be posted
                if (document.Status != DocumentStatus.Approved)
                    throw new DomainException("لا يمكن Posting مستند غير موافق عليه");
                
                foreach (var line in document.Lines)
                {
                    // INV-03: Check availability BEFORE posting
                    var currentBalance = await _stockRepository.GetBalanceAsync(
                        line.ItemId, document.WarehouseId, "DEFAULT", ct);
                    
                    decimal delta = CalculateDelta(document.DocumentType, line.Quantity);
                    
                    // RED LINE: Cannot issue more than available
                    if ((document.DocumentType == StockDocumentType.Issue || 
                         document.DocumentType == StockDocumentType.Transfer) 
                        && currentBalance + delta < 0)
                    {
                        throw new DomainException(
                            $"رصيد غير كافٍ. المتاح: {currentBalance}, المطلوب: {Math.Abs(delta)}");
                    }
                    
                    decimal newBalance = currentBalance + delta;
                    
                    // INV-07: Create immutable ledger entry (append-only)
                    var ledgerEntry = new StockLedgerEntry(
                        document.Id,
                        line.ItemId,
                        document.WarehouseId,
                        "DEFAULT",
                        delta,
                        newBalance,
                        document.DocumentType.ToString(),
                        $"ITEM-{line.ItemId}",
                        $"WH-{document.WarehouseId}",
                        null
                    );
                    
                    await _stockRepository.AddLedgerEntryAsync(ledgerEntry, ct);
                }
                
                // Mark document as posted
                document.Status = DocumentStatus.Posted;
                await _stockRepository.UpdateAsync(document, ct);
                
                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }
        }
        
        /// <summary>
        /// Reverses a posted document by creating linked reversal entries.
        /// RED LINE: Original entries are NEVER modified or deleted.
        /// </summary>
        public async Task ReverseDocumentAsync(Guid documentId, Guid reversedBy = default, string reason = "Reversal", CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new DomainException("سبب الإلغاء مطلوب");
            
            await _unitOfWork.BeginTransactionAsync(ct);
            try
            {
                var document = await _stockRepository.GetByIdWithLinesAsync(documentId, ct)
                    ?? throw new NotFoundException($"مستند المخزون {documentId} غير موجود");
                
                // RED LINE: Only posted documents can be reversed
                if (document.Status != DocumentStatus.Posted)
                    throw new DomainException("لا يمكن عكس مستند غير منشور");
                
                // Check if already reversed
                if (await _stockRepository.HasReversalAsync(documentId, ct))
                    throw new DomainException("هذا المستند تم عكسه مسبقاً");
                
                // Create reversal entries (opposite direction)
                foreach (var line in document.Lines)
                {
                    var currentBalance = await _stockRepository.GetBalanceAsync(
                        line.ItemId, document.WarehouseId, "DEFAULT", ct);
                    
                    // Reverse the delta
                    decimal originalDelta = CalculateDelta(document.DocumentType, line.Quantity);
                    decimal reversalDelta = -originalDelta;
                    decimal newBalance = currentBalance + reversalDelta;
                    
                    // For reversal, we need the original entry ID - using document ID as reference
                    var reversalEntry = new StockLedgerEntry(
                        document.Id,
                        line.ItemId,
                        document.WarehouseId,
                        "DEFAULT",
                        reversalDelta,
                        newBalance,
                        $"REVERSAL-{document.DocumentType}",
                        $"ITEM-{line.ItemId}",
                        $"WH-{document.WarehouseId}",
                        document.Id  // Reference to original document
                    );
                    
                    await _stockRepository.AddLedgerEntryAsync(reversalEntry, ct);
                }
                
                // Mark document as cancelled
                document.Status = DocumentStatus.Cancelled;
                await _stockRepository.UpdateAsync(document, ct);
                
                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }
        }
        
        /// <summary>
        /// Calculate delta based on document type:
        /// - Receipt: positive (increases balance)
        /// - Issue: negative (decreases balance)
        /// - Transfer: negative (decreases from source)
        /// </summary>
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
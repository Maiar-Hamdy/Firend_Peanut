# StockPostingKernel Deep Analysis
Generated: 2026-12-18 10:35:11

---
## 1. StockDocument

```csharp
using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory;

public enum StockDocumentType { Issue, Receipt, Transfer }

public class StockDocument : AggregateRoot
{
    public StockDocumentType DocumentType { get; set; }
    public Guid ReferenceId { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public DateOnly DocumentDate { get; set; }
    public DocumentStatus Status { get; set; }
    public string DocumentNo { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public virtual ICollection<StockDocumentLine> Lines { get; set; } = new List<StockDocumentLine>();

    public StockDocument() { }

    public StockDocument(
        Guid id,
        StockDocumentType documentType,
        Guid referenceId,
        string referenceType,
        Guid warehouseId,
        DateOnly documentDate)
    {
        Id = id;
        DocumentType = documentType;
        ReferenceId = referenceId;
        ReferenceType = referenceType;
        WarehouseId = warehouseId;
        DocumentDate = documentDate;
        Status = DocumentStatus.Draft;
        DocumentNo = $"SD-{DateTime.UtcNow:yyyyMMddHHmmss}";
        CreatedAt = DateTime.UtcNow;
    }
}

``` 

## 2. StockDocumentLine

```csharp
using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory;

/// <summary>
/// INV-10: Stock Document Line with support for actual/book quantities (Stock Count)
/// </summary>
public class StockDocumentLine : Entity
{
    public Guid StockDocumentId { get; set; }
    public Guid ItemId { get; set; }
    public decimal Quantity { get; set; }
    
    // INV-10: For Stock Count - actual quantity counted vs book quantity expected
    public decimal? ActualQuantity { get; set; }
    public decimal? BookQuantity { get; set; }

    public StockDocumentLine() { }

    public StockDocumentLine(Guid stockDocumentId, Guid itemId, decimal quantity)
    {
        StockDocumentId = stockDocumentId;
        ItemId = itemId;
        Quantity = quantity;
    }

    /// <summary>
    /// INV-10: Set count quantities for variance calculation
    /// </summary>
    public void SetCountQuantities(decimal actualQuantity, decimal bookQuantity)
    {
        ActualQuantity = actualQuantity;
        BookQuantity = bookQuantity;
    }

    /// <summary>
    /// INV-10: Calculate variance between actual and book quantities
    /// </summary>
    public decimal GetVariance()
    {
        var actual = ActualQuantity ?? Quantity;
        var book = BookQuantity ?? Quantity;
        return actual - book;
    }
}

``` 

## 3. Quantity Value Object

**Location:** `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Domain\Common\ValueObjects\Quantity.cs` 

```csharp
using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Common.ValueObjects;

public class Quantity : ValueObject
{
    // Private parameterless constructor for EF Core materialization (Pure C#)
    private Quantity() { }

    public decimal Value { get; private set; }
    public string UnitCode { get; private set; } = null!;

    public Quantity(decimal value, string unitCode)
    {
        Value = Guard.AgainstZeroOrNegative(value, nameof(value));
        UnitCode = Guard.AgainstNullOrWhiteSpace(unitCode, nameof(unitCode)).ToUpperInvariant();
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
        yield return UnitCode;
    }
}

``` 

## 4. StockLedgerEntry

```csharp
using System;
using FriendPeanut.Domain.Exceptions;

namespace FriendPeanut.Domain.Inventory
{
    /// <summary>
    /// INV-02, INV-07: Append-only Stock Ledger Entry
    /// </summary>
    public class StockLedgerEntry
    {
        public Guid Id { get; private set; }
        public Guid StockDocumentId { get; private set; }
        public Guid ItemId { get; private set; }
        public Guid WarehouseId { get; private set; }
        public string LotNumber { get; private set; } = null!;
        public decimal Quantity { get; private set; }
        public decimal BalanceAfter { get; private set; }
        public decimal UnitCost { get; private set; }
        public string TransactionType { get; private set; } = null!;
        public DateTime OccurredAtUtc { get; private set; }
        public Guid? ReversesEntryId { get; private set; }
        public string ItemCodeSnapshot { get; private set; } = null!;
        public string WarehouseCodeSnapshot { get; private set; } = null!;

        private StockLedgerEntry() { }

        public StockLedgerEntry(Guid docId, Guid itemId, Guid whId, string lot, 
            decimal qty, decimal balance, string transactionType, 
            string itemCode, string whCode, Guid? reversesId = null)
        {
            if (qty == 0) throw new DomainException("كمية الحركة لا يمكن أن تكون صفراً");
            if (itemId == Guid.Empty || whId == Guid.Empty) 
                throw new DomainException("معرفات الصنف أو المخزن غير صالحة");
            
            Id = Guid.NewGuid();
            StockDocumentId = docId;
            ItemId = itemId;
            WarehouseId = whId;
            LotNumber = lot ?? "DEFAULT";
            Quantity = qty;
            BalanceAfter = balance;
            TransactionType = transactionType;
            OccurredAtUtc = DateTime.UtcNow;
            ItemCodeSnapshot = itemCode;
            WarehouseCodeSnapshot = whCode;
            ReversesEntryId = reversesId;
        }
    }
}

``` 

## 5. StockBalance

```csharp
using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.ValueObjects;
using FriendPeanut.Domain.Events;

namespace FriendPeanut.Domain.Inventory;

/// <summary>
/// Represents the current stock balance for an item in a specific warehouse and lot.
/// Raises domain events when quantity changes for audit and integration.
/// </summary>
public class StockBalance : AggregateRoot
{
    public Guid ItemId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid? LotId { get; private set; }
    public Quantity OnHandQuantity { get; private set; } = null!;
    public Quantity ReservedQuantity { get; private set; } = null!;
    public Quantity AvailableQuantity => new Quantity(
        Math.Max(0, OnHandQuantity.Value - ReservedQuantity.Value),
        OnHandQuantity.UnitCode);

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private StockBalance() { }

    public StockBalance(Guid id, Guid itemId, Guid warehouseId, Guid? lotId, decimal initialQuantity)
        : base(id)
    {
        ItemId = itemId;
        WarehouseId = warehouseId;
        LotId = lotId;
        OnHandQuantity = new Quantity(Math.Max(0, initialQuantity), "KG");
        ReservedQuantity = new Quantity(0, "KG");
    }

    public void AddQuantity(decimal amount, Guid changedBy, string reason)
    {
        if (amount <= 0)
            throw new Common.Exceptions.DomainException("Add amount must be positive.");

        var previous = OnHandQuantity.Value;
        OnHandQuantity = new Quantity(OnHandQuantity.Value + amount, OnHandQuantity.UnitCode);
        
        _domainEvents.Add(new StockBalanceChangedEvent(
            ItemId, WarehouseId, LotId, previous, OnHandQuantity.Value, reason, changedBy));
    }

    public void DeductQuantity(decimal amount, Guid changedBy, string reason)
    {
        if (amount <= 0)
            throw new Common.Exceptions.DomainException("Deduct amount must be positive.");

        var newQuantity = OnHandQuantity.Value - amount;
        if (newQuantity < 0)
            throw new Common.Exceptions.DomainException(
                $"Cannot deduct {amount} - would result in negative balance. Current: {OnHandQuantity.Value}");

        var previous = OnHandQuantity.Value;
        OnHandQuantity = new Quantity(newQuantity, OnHandQuantity.UnitCode);
        
        _domainEvents.Add(new StockBalanceChangedEvent(
            ItemId, WarehouseId, LotId, previous, OnHandQuantity.Value, reason, changedBy));
    }

    public void ReserveQuantity(decimal amount)
    {
        if (amount <= 0)
            throw new Common.Exceptions.DomainException("Reserve amount must be positive.");

        if (AvailableQuantity.Value < amount)
            throw new Common.Exceptions.DomainException(
                $"Cannot reserve {amount} - only {AvailableQuantity.Value} available.");

        ReservedQuantity = new Quantity(ReservedQuantity.Value + amount, ReservedQuantity.UnitCode);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}

``` 

## 6. IStockRepository

**Location:** `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Domain\Repositories\IStockRepository.cs` 

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Repositories
{
    public interface IStockRepository
    {
        Task<StockDocument?> GetByIdWithLinesAsync(Guid documentId, CancellationToken ct);
        Task<decimal> GetBalanceAsync(Guid itemId, Guid warehouseId, string lotNumber, CancellationToken ct);
        Task AddAsync(StockDocument document, CancellationToken ct);
        Task UpdateAsync(StockDocument document, CancellationToken ct);
        Task AddLedgerEntryAsync(StockLedgerEntry entry, CancellationToken ct);
        Task<bool> HasReversalAsync(Guid originalDocumentId, CancellationToken ct);
    }
}

``` 

## 7. IStockBalanceRepository

**Location:** `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Domain\Abstractions\IStockBalanceRepository.cs` 

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Abstractions;

public interface IStockBalanceRepository
{
    Task<StockBalance?> GetByItemWarehouseLotAsync(Guid itemId, Guid warehouseId, Guid? lotId, CancellationToken ct = default);
    Task<IReadOnlyList<StockBalance>> GetByItemIdAsync(Guid itemId, CancellationToken ct = default);
    Task LockBalanceForUpdateAsync(Guid itemId, Guid warehouseId, Guid? lotId, CancellationToken ct = default);
    Task AddAsync(StockBalance balance, CancellationToken ct = default);
    void Update(StockBalance balance);
}
``` 

## 8. Existing Usage Patterns

Files that use stock APIs (for reference):

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\Contracts\Stock\IStockFactsProvider.cs` 

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.DTOs.Stock;

namespace FriendPeanut.Application.Contracts.Stock;

/// <summary>
/// CONTRACT-002: Stock Facts Provider Interface
/// Handoff to: Mohamed (AI Runtime)
/// 
/// Purpose:
/// - Read-only access to stock facts for AI tools
/// - Source-backed data (no hallucination)
/// - Preserves units, currencies, ownership, pending/denied states
/// - Permission-scoped (user scope enforced)
/// 
/// RED LINES ENFORCED:
/// - No direct database access for the model
/// - No arbitrary SQL/URL
/// - No write tools
/// - All facts are source-backed
/// </summary>
public interface IStockFactsProvider
{
    /// <summary>
    /// Gets current stock balance for an item in a warehouse.
    /// Returns null if no stock exists (not zero).
    /// </summary>
    Task<StockBalanceDto?> GetBalanceAsync(
        Guid itemId,
        Guid warehouseId,
        Guid userId,
        CancellationToken ct);
    
    /// <summary>
    /// Gets stock balances for multiple items (batch query).
    /// </summary>
    Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(
        IReadOnlyList<Guid> itemIds,
        Guid warehouseId,
        Guid userId,
        CancellationToken ct);
    
    /// <summary>
    /// Gets ledger history for an item (immutable, source-backed).
    /// </summary>
    Task<IReadOnlyList<StockLedgerEntryDto>> GetLedgerHistoryAsync(
        Guid itemId,
        Guid warehouseId,
        Guid userId,
        int limit,
        CancellationToken ct);
    
    /// <summary>
    /// Gets a stock document with its lines (read-only).
    /// </summary>
    Task<StockDocumentDto?> GetDocumentAsync(
        Guid documentId,
        Guid userId,
        CancellationToken ct);
}
``` 

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\DTOs\Stock\StockLedgerEntryDto.cs` 

```csharp
using System;

namespace FriendPeanut.Application.DTOs.Stock;

/// <summary>
/// DTO-003: Stock Ledger Entry DTO
/// 
/// RED LINE ENFORCED:
/// - Ledger entries are IMMUTABLE (read-only in UI)
/// - Reversals appear as separate entries with ReversalOfEntryId
/// - Posted history is NEVER modified
/// </summary>
public record StockLedgerEntryDto(
    string Id,
    string ItemId,
    string ItemCode,
    string WarehouseId,
    string WarehouseName,
    string StockDocumentId,
    string DocumentNumber,
    string MovementType,        // "In" | "Out"
    string Quantity,            // Decimal as string: "100.000"
    string? UnitCost,
    string PostedAtUtc,         // ISO-8601 UTC
    string PostedByUserId,
    string? ReversalOfEntryId,  // Non-null if this is a reversal
    string? ReversalReason,
    string Reference
);
``` 

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\Features\Agriculture\IssueStageInputs\IssueStageInputsHandler.cs` 

```csharp
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Agriculture.IssueStageInputs;

public class IssueStageInputsHandler
{
    private readonly IStockBalanceRepository _stockBalanceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public IssueStageInputsHandler(IStockBalanceRepository stockBalanceRepository, IUnitOfWork unitOfWork)
    {
        _stockBalanceRepository = stockBalanceRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(IssueStageInputsCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var balance = await _stockBalanceRepository.GetByItemWarehouseLotAsync(
                command.ItemId, Guid.Empty, command.LotId, ct);
                
            if (balance == null)
                return Result.Failure("Stock balance not found.");

            balance.DeductQuantity(command.QuantityBase, Guid.Empty, "Stage input issue");
            _stockBalanceRepository.Update(balance);

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result.Failure(ex.Message);
        }
    }
}








``` 

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\Features\Inventory\AdjustStock\AdjustStockHandler.cs` 

```csharp
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public class AdjustStockHandler
{
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public AdjustStockHandler(IStockBalanceRepository balanceRepo, IUnitOfWork unitOfWork)
    {
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(AdjustStockCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            await _balanceRepo.LockBalanceForUpdateAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            var balance = await _balanceRepo.GetByItemWarehouseLotAsync(command.ItemId, command.WarehouseId, command.LotId, ct);
            
            if (balance == null)
            {
                if (command.AdjustmentAmount < 0)
                    return Result.Failure("Cannot adjust negative amount on non-existent balance.");
                
                balance = new StockBalance(Guid.NewGuid(), command.ItemId, command.WarehouseId, command.LotId, command.AdjustmentAmount);
                await _balanceRepo.AddAsync(balance, ct);
            }
            else
            {
                // FIXED: Use new signature with changedBy and reason
                if (command.AdjustmentAmount > 0)
                {
                    balance.AddQuantity(command.AdjustmentAmount, command.AdjustedBy, command.Reason ?? "Stock adjustment");
                }
                else if (command.AdjustmentAmount < 0)
                {
                    balance.DeductQuantity(Math.Abs(command.AdjustmentAmount), command.AdjustedBy, command.Reason ?? "Stock adjustment");
                }
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result.Failure(ex.Message);
        }
    }
}




``` 

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\Features\Manufacturing\ExecuteSortingOrder\ExecuteSortingOrderHandler.cs` 

```csharp
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common.Exceptions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;

namespace FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;

public class ExecuteSortingOrderHandler
{
    private readonly FriendPeanut.Domain.Abstractions.IRepository<ProductionOrder> _orderRepo;
    private readonly IStockBalanceRepository _balanceRepo;
    private readonly IUnitOfWork _unitOfWork;

    public ExecuteSortingOrderHandler(FriendPeanut.Domain.Abstractions.IRepository<ProductionOrder> orderRepo, IStockBalanceRepository balanceRepo, IUnitOfWork unitOfWork)
    {
        _orderRepo = orderRepo;
        _balanceRepo = balanceRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> HandleAsync(ExecuteSortingOrderCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var order = await _orderRepo.GetByIdAsync(command.SortingOrderId, ct);
            if (order == null) return Result.Failure("Sorting order not found.");

            // 1. DEDUCT INPUTS
            foreach (var input in command.Inputs)
            {
                await _balanceRepo.LockBalanceForUpdateAsync(input.ItemId, command.WarehouseId, input.LotId, ct);
                var balance = await _balanceRepo.GetByItemWarehouseLotAsync(input.ItemId, command.WarehouseId, input.LotId, ct);
                
                if (balance == null) throw new DomainException($"Input item {input.ItemId} not found in stock.");
                
                // FIXED: DeductQuantity now requires (amount, changedBy, reason)
                balance.DeductQuantity(input.QuantityBase, command.ExecutedBy, $"Sorting order input - Order {command.SortingOrderId}");
            }

            // 2. ADD OUTPUTS
            foreach (var output in command.Outputs)
            {
                await _balanceRepo.LockBalanceForUpdateAsync(output.ItemId, command.WarehouseId, output.LotId, ct);
                var balance = await _balanceRepo.GetByItemWarehouseLotAsync(output.ItemId, command.WarehouseId, output.LotId, ct);
                
                if (balance == null)
                {
                    balance = new StockBalance(Guid.NewGuid(), output.ItemId, command.WarehouseId, output.LotId, output.QuantityBase);
                    await _balanceRepo.AddAsync(balance, ct);
                }
                else
                {
                    // FIXED: AddQuantity now requires (amount, changedBy, reason)
                    balance.AddQuantity(output.QuantityBase, command.ExecutedBy, $"Sorting order output - Order {command.SortingOrderId}");
                }
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result.Success();
        }
        catch (DomainException ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result.Failure(ex.Message);
        }
    }
}




``` 

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\Features\Manufacturing\PostSortingOrderAtomic\PostSortingOrderAtomicHandler.cs` 

```csharp
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Application.Features.Manufacturing.PostSortingOrderAtomic
{
    public record PostSortingOrderAtomicCommand(Guid SortingOrderId, Guid ExecutedByUserId);

    public class PostSortingOrderAtomicHandler : ICommandHandler<PostSortingOrderAtomicCommand, Result<bool>>
    {
        private readonly IApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;

        public PostSortingOrderAtomicHandler(IApplicationDbContext context, IUnitOfWork unitOfWork)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        public async Task<Result<bool>> HandleAsync(PostSortingOrderAtomicCommand command, CancellationToken cancellationToken)
        {
            try
            {
                await _unitOfWork.BeginTransactionAsync(cancellationToken);

                var order = await _context.ProductionOrders
                    .Include(o => o.Inputs)
                    .Include(o => o.Outputs)
                    .FirstOrDefaultAsync(o => o.Id == command.SortingOrderId, cancellationToken);

                if (order == null)
                {
                    return Result<bool>.Failure("ProductionOrder not found.");
                }

                if (order.Status == DocumentStatus.Posted)
                {
                    return Result<bool>.Failure("Order is already posted. Idempotency check triggered.");
                }

                // 1. Deduct Input Quantities (Raw Materials)
                foreach (var input in order.Inputs)
                {
                    var balance = await _context.StockBalances
                        .FirstOrDefaultAsync(b => b.ItemId == input.ItemId && 
                                                  b.WarehouseId == input.WarehouseId && 
                                                  b.LotId == input.LotId, cancellationToken);

                    if (balance == null)
                    {
                        return Result<bool>.Failure($"Stock balance not found for input item {input.ItemId} in warehouse {input.WarehouseId}.");
                    }

                    // Domain-driven: Let the aggregate enforce business rules (throws DomainException if insufficient)
                    balance.DeductQuantity(input.Quantity, command.ExecutedByUserId, $"Production Order {order.Id} Input Deduction");
                }

                // 2. Add Output Quantities (Finished Goods)
                foreach (var output in order.Outputs)
                {
                    var balance = await _context.StockBalances
                        .FirstOrDefaultAsync(b => b.ItemId == output.ItemId && 
                                                  b.WarehouseId == output.WarehouseId && 
                                                  b.LotId == output.LotId, cancellationToken);

                    if (balance == null)
                    {
                        balance = new StockBalance(Guid.NewGuid(), output.ItemId, output.WarehouseId, output.LotId, 0m);
                        _context.StockBalances.Add(balance);
                    }

                    balance.AddQuantity(output.Quantity, command.ExecutedByUserId, $"Production Order {order.Id} Output Addition");
                }

                // 3. Mark Order as Posted
                order.MarkAsPosted();
                _context.ProductionOrders.Update(order);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                return Result<bool>.Success(true);
            }
            catch (DomainException ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result<bool>.Failure($"Domain rule violated: {ex.Message}");
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                return Result<bool>.Failure($"Atomic posting failed: {ex.Message}");
            }
        }
    }
}

``` 

### `F:\Yooora\Projects\Official Friend Peanut\Firend_Peanut\src\backend\FriendPeanut.Application\Services\AtomicPostingKernel.cs` 

```csharp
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
    /// </summary>
    public interface IAtomicPostingKernel
    {
        Task PostDocumentAsync(Guid documentId, CancellationToken ct);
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

        public async Task PostDocumentAsync(Guid documentId, CancellationToken ct)
        {
            await _unitOfWork.BeginTransactionAsync(ct);
            
            try
            {
                var document = await _stockRepository.GetByIdWithLinesAsync(documentId, ct)
                    ?? throw new NotFoundException($"مستند المخزون {documentId} غير موجود");

                // التحقق من الحالة - استخدام DocumentStatus enum
                if (document.Status != DocumentStatus.Approved)
                    throw new DomainException("لا يمكن اعتماد مستند غير موافق عليه");

                foreach (var line in document.Lines)
                {
                    // INV-03: التحقق من التوفر
                    var currentBalance = await _stockRepository.GetBalanceAsync(
                        line.ItemId, document.WarehouseId, "DEFAULT", ct);

                    // حساب delta (التغيير في الرصيد) بناءً على نوع المستند
                    // StockDocumentType يحتوي فقط على: Issue, Receipt, Transfer
                    decimal delta = CalculateDelta(document.DocumentType, line.Quantity);

                    // التحقق من عدم السالب في حالة Issue أو Transfer
                    if ((document.DocumentType == StockDocumentType.Issue || 
                         document.DocumentType == StockDocumentType.Transfer) 
                        && currentBalance + delta < 0)
                    {
                        throw new DomainException(
                            $"رصيد غير كافٍ. المتاح: {currentBalance}, المطلوب: {Math.Abs(delta)}");
                    }

                    decimal newBalance = currentBalance + delta;

                    // INV-07: إنشاء حركة في Ledger (Append-only)
                    var ledgerEntry = new StockLedgerEntry(
                        document.Id,
                        line.ItemId,
                        document.WarehouseId,
                        "DEFAULT",
                        delta,
                        newBalance,
                        document.DocumentType.ToString(),
                        "ITEM-SNAPSHOT",
                        "WH-SNAPSHOT",
                        null
                    );

                    await _stockRepository.AddLedgerEntryAsync(ledgerEntry, ct);
                }

                // تغيير حالة المستند إلى Posted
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
        /// حساب delta (التغيير في الرصيد) بناءً على نوع المستند
        /// - Receipt: زيادة الرصيد (delta موجب)
        /// - Issue: نقصان الرصيد (delta سالب)
        /// - Transfer: نقصان من المخزن المصدر (delta سالب)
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

``` 


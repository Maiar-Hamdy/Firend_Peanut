using FriendPeanut.Domain.Repositories;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Shared;

namespace FriendPeanut.Application.Services;

public interface IManufacturingService
{
    Task<Guid> ExecuteRunAsync(Guid runDefinitionId, decimal inputQuantity, CancellationToken ct);
}

public class ManufacturingService : IManufacturingService
{
    private readonly IApplicationDbContext _context;
    private readonly IMasterDataRepository _masterDataRepository;
    private readonly ITransactionManager _transactionManager;

    public ManufacturingService(
        IApplicationDbContext context,
        IMasterDataRepository masterDataRepository,
        ITransactionManager transactionManager)
    {
        _context = context;
        _masterDataRepository = masterDataRepository;
        _transactionManager = transactionManager;
    }

    public async Task<Guid> ExecuteRunAsync(Guid runDefinitionId, decimal inputQuantity, CancellationToken ct)
    {
        if (inputQuantity <= 0)
            throw new DomainException("كمية المدخلات يجب أن تكون أكبر من صفر");

        var run = await _masterDataRepository.GetRunDefinitionAsync(runDefinitionId, ct)
            ?? throw new DomainException($"تعريف التشغيلة {runDefinitionId} غير موجود");

        await using var transaction = await _transactionManager.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);

        try
        {
            decimal outputQuantity = inputQuantity * (run.StandardYieldPercentage / 100m);
            decimal wasteQuantity = inputQuantity - outputQuantity;

            var businessDate = DateOnly.FromDateTime(DateTime.UtcNow);
            
            // MFG-01: Dynamically resolve warehouse IDs from database (No hardcoded GUIDs)
            var factoryWarehouseId = await GetFactoryWarehouseAsync(run.FactoryType, ct);
            var wasteWarehouseId = await GetWasteWarehouseAsync(ct);
            var docId = Guid.NewGuid();

            // Create Issue Document for Inputs
            var issueDoc = new StockDocument(
                docId,
                StockDocumentType.Issue,
                runDefinitionId,
                "ManufacturingRun",
                factoryWarehouseId,
                businessDate
            );
            issueDoc.Lines.Add(new StockDocumentLine(docId, run.InputItemId, inputQuantity));
            _context.StockDocuments.Add(issueDoc);

            // Create Receipt Document for Outputs
            var receiptDocId = Guid.NewGuid();
            var receiptDoc = new StockDocument(
                receiptDocId,
                StockDocumentType.Receipt,
                docId,
                "ManufacturingOutput",
                factoryWarehouseId,
                businessDate
            );
            receiptDoc.Lines.Add(new StockDocumentLine(receiptDocId, run.OutputItemId, outputQuantity));
            _context.StockDocuments.Add(receiptDoc);

            // MFG-03: Handle Waste (MZ-012)
            if (wasteQuantity > 0 && run.WasteItemId.HasValue)
            {
                var wasteDocId = Guid.NewGuid();
                var wasteDoc = new StockDocument(
                    wasteDocId,
                    StockDocumentType.Receipt,
                    docId,
                    "ManufacturingWaste",
                    wasteWarehouseId,
                    businessDate
                );
                wasteDoc.Lines.Add(new StockDocumentLine(wasteDocId, run.WasteItemId.Value, wasteQuantity));
                _context.StockDocuments.Add(wasteDoc);
            }

            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return receiptDocId;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<Guid> GetFactoryWarehouseAsync(string factoryType, CancellationToken ct)
    {
        var code = factoryType switch {
            "F1" => "F1",
            "F2" => "F2",
            "F3" => "F3",
            _ => throw new DomainException($"نوع المصنع {factoryType} غير معروف")
        };
        
        var warehouse = await _context.Warehouses
            .FirstOrDefaultAsync(w => w.Code == code || w.NameAr.Contains(code), ct);
            
        if (warehouse == null)
            throw new DomainException($"مستودع المصنع {factoryType} غير موجود في البيانات الأساسية. يرجى التحقق من بيانات التهيئة.");
            
        return warehouse.Id;
    }

    private async Task<Guid> GetWasteWarehouseAsync(CancellationToken ct)
    {
        var warehouse = await _context.Warehouses
            .FirstOrDefaultAsync(w => w.Code == "WASTE" || w.NameAr.Contains("هالك") || w.NameAr.Contains("تالف"), ct);
            
        if (warehouse == null)
            throw new DomainException("مستودع الهالك غير موجود في البيانات الأساسية. يرجى التحقق من بيانات التهيئة.");
            
        return warehouse.Id;
    }
}


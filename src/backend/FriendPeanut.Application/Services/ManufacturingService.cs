using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    public interface IManufacturingService
    {
        Task<Guid> ExecuteRunAsync(Guid runDefinitionId, decimal inputQuantity, CancellationToken ct);
    }

    public class ManufacturingService : IManufacturingService
    {
        private readonly IStockRepository _stockRepository;
        private readonly IMasterDataRepository _masterDataRepository;
        private readonly IUnitOfWork _unitOfWork;

        public ManufacturingService(
            IStockRepository stockRepository,
            IMasterDataRepository masterDataRepository,
            IUnitOfWork unitOfWork)
        {
            _stockRepository = stockRepository;
            _masterDataRepository = masterDataRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<Guid> ExecuteRunAsync(Guid runDefinitionId, decimal inputQuantity, CancellationToken ct)
        {
            if (inputQuantity <= 0)
                throw new DomainException("كمية المدخلات يجب أن تكون أكبر من صفر");

            var run = await _masterDataRepository.GetRunDefinitionAsync(runDefinitionId, ct)
                ?? throw new NotFoundException($"تعريف التشغيلة {runDefinitionId} غير موجود");

            await _unitOfWork.BeginTransactionAsync(ct);
            
            try
            {
                decimal outputQuantity = inputQuantity * (run.StandardYieldPercentage / 100m);
                decimal wasteQuantity = inputQuantity - outputQuantity;

                var businessDate = DateOnly.FromDateTime(DateTime.UtcNow);
                var factoryWarehouseId = GetFactoryWarehouse(run.FactoryType);
                var docId = Guid.NewGuid();

                // MFG-08: إنشاء مستند صرف للمدخلات
                // StockDocument(Guid id, StockDocumentType documentType, Guid referenceId, string referenceType, Guid warehouseId, DateOnly documentDate)
                var issueDoc = new StockDocument(
                    docId,
                    StockDocumentType.Issue,
                    runDefinitionId,
                    "ManufacturingRun",
                    factoryWarehouseId,
                    businessDate
                );
                
                // StockDocumentLine(Guid stockDocumentId, Guid itemId, decimal quantity)
                issueDoc.Lines.Add(new StockDocumentLine(docId, run.InputItemId, inputQuantity));
                await _stockRepository.AddAsync(issueDoc, ct);

                // إنشاء مستند استلام للمخرجات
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
                await _stockRepository.AddAsync(receiptDoc, ct);

                // MFG-03: معالجة الهالك MZ-012
                if (wasteQuantity > 0 && run.WasteItemId.HasValue)
                {
                    var wasteDocId = Guid.NewGuid();
                    var wasteDoc = new StockDocument(
                        wasteDocId,
                        StockDocumentType.Receipt,
                        docId,
                        "ManufacturingWaste",
                        GetWasteWarehouse(),
                        businessDate
                    );
                    wasteDoc.Lines.Add(new StockDocumentLine(wasteDocId, run.WasteItemId.Value, wasteQuantity));
                    await _stockRepository.AddAsync(wasteDoc, ct);
                }

                await _unitOfWork.SaveChangesAsync(ct);
                await _unitOfWork.CommitTransactionAsync(ct);

                return receiptDocId;
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync(ct);
                throw;
            }
        }

        private Guid GetFactoryWarehouse(string factoryType)
        {
            return factoryType switch
            {
                "F1" => Guid.Parse("11111111-1111-1111-1111-111111111104"),
                "F2" => Guid.Parse("11111111-1111-1111-1111-111111111105"),
                "F3" => Guid.Parse("11111111-1111-1111-1111-111111111106"),
                _ => throw new DomainException($"نوع المصنع {factoryType} غير معروف")
            };
        }

        private Guid GetWasteWarehouse()
        {
            return Guid.Parse("11111111-1111-1111-1111-111111111101");
        }
    }
}

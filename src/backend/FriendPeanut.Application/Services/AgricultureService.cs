using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    public record HarvestRequest(Guid SeasonId, Guid WarehouseId, Guid ItemId, decimal Quantity, string LotNumber);

    public interface IAgricultureService
    {
        Task<Guid> RecordHarvestAsync(HarvestRequest request, CancellationToken ct);
    }

    public class AgricultureService : IAgricultureService
    {
        private readonly IStockRepository _stockRepo;
        private readonly IAgricultureRepository _agriRepo;
        private readonly IUnitOfWork _uow;
        private readonly IAtomicPostingKernel _atomicKernel;

        public AgricultureService(IStockRepository stockRepo, IAgricultureRepository agriRepo, IUnitOfWork uow, IAtomicPostingKernel atomicKernel)
        {
            _stockRepo = stockRepo;
            _agriRepo = agriRepo;
            _uow = uow;
            _atomicKernel = atomicKernel;
        }

        public async Task<Guid> RecordHarvestAsync(HarvestRequest request, CancellationToken ct)
        {
            // AGR-10: Zero-Trust - منع Guid.Empty تماماً
            if (request.WarehouseId == Guid.Empty) throw new DomainException("AGR-10: معرف المخزن مطلوب ولا يمكن أن يكون فارغاً");
            if (request.ItemId == Guid.Empty) throw new DomainException("AGR-10: معرف الصنف الزراعي مطلوب ولا يمكن أن يكون فارغاً");
            if (request.Quantity <= 0) throw new DomainException("AGR-10: كمية المحصول يجب أن تكون أكبر من صفر");

            var season = await _agriRepo.GetSeasonByIdAsync(request.SeasonId, ct) ?? throw new NotFoundException("الموسم غير موجود");
            if (season.IsClosed) throw new DomainException("لا يمكن تسجيل حصاد لموسم مغلق");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                var harvestDoc = new Domain.Inventory.StockDocument(
                    Guid.NewGuid(),
                    Domain.Inventory.StockDocumentType.Receipt,
                    request.SeasonId,
                    "AGRI-HARVEST",
                    request.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );
                
                harvestDoc.Lines.Add(new Domain.Inventory.StockDocumentLine(harvestDoc.Id, request.ItemId, request.Quantity));
                await _stockRepo.AddAsync(harvestDoc, ct);
                await _uow.SaveChangesAsync(ct);

                // AGR-10: استخدام الـ Atomic Kernel لضمان تحديث الـ Ledger
                await _atomicKernel.PostDocumentAsync(harvestDoc.Id, ct);
                
                await _uow.CommitTransactionAsync(ct);
                return harvestDoc.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }
    }
}

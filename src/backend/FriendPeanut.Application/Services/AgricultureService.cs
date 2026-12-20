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
    public record AgriculturalCostRequest(Guid SeasonId, Guid BayftId, decimal Amount, string Description);

    public interface IAgricultureService
    {
        Task<Guid> RecordHarvestAsync(HarvestRequest request, CancellationToken ct);
        Task<Guid> IssueStageInputAsync(StageInputRequest request, CancellationToken ct);
        Task<Guid> RecordAgriculturalCostAsync(AgriculturalCostRequest request, CancellationToken ct);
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
            if (request.WarehouseId == Guid.Empty) throw new DomainException("AGR-10: معرف المخزن مطلوب");
            if (request.ItemId == Guid.Empty) throw new DomainException("AGR-10: معرف الصنف الزراعي مطلوب");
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

        // AGR-05: Stage Inputs
        public async Task<Guid> IssueStageInputAsync(StageInputRequest request, CancellationToken ct)
        {
            if (request.StageId == Guid.Empty) throw new DomainException("AGR-05: معرف المرحلة مطلوب");
            if (request.WarehouseId == Guid.Empty) throw new DomainException("AGR-05: معرف المخزن مطلوب");
            if (request.ItemId == Guid.Empty) throw new DomainException("AGR-05: معرف الصنف مطلوب");
            if (request.Quantity <= 0) throw new DomainException("AGR-05: الكمية يجب أن تكون أكبر من صفر");

            _ = await _agriRepo.GetStageByIdAsync(request.StageId, ct) ?? throw new NotFoundException("المرحلة غير موجودة");

            await _uow.BeginTransactionAsync(ct);
            try
            {
                var issueDoc = new Domain.Inventory.StockDocument(
                    Guid.NewGuid(),
                    Domain.Inventory.StockDocumentType.Issue,
                    request.StageId,
                    "AGRI-STAGE-INPUT",
                    request.WarehouseId,
                    DateOnly.FromDateTime(DateTime.UtcNow)
                );

                issueDoc.Lines.Add(new Domain.Inventory.StockDocumentLine(issueDoc.Id, request.ItemId, request.Quantity));
                await _stockRepo.AddAsync(issueDoc, ct);
                await _uow.SaveChangesAsync(ct);

                await _atomicKernel.PostDocumentAsync(issueDoc.Id, ct);

                await _uow.CommitTransactionAsync(ct);
                return issueDoc.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(ct);
                throw;
            }
        }

        // AGR-11: Recorded Agricultural Costs
        public async Task<Guid> RecordAgriculturalCostAsync(AgriculturalCostRequest request, CancellationToken ct)
        {
            if (request.SeasonId == Guid.Empty) throw new DomainException("AGR-11: معرف الموسم مطلوب");
            if (request.Amount <= 0) throw new DomainException("AGR-11: التكلفة يجب أن تكون أكبر من صفر");

            var season = await _agriRepo.GetSeasonByIdAsync(request.SeasonId, ct) ?? throw new NotFoundException("الموسم غير موجود");
            if (season.IsClosed) throw new DomainException("لا يمكن تسجيل تكاليف لموسم مغلق");

            var cost = new AgriculturalCost
            {
                SeasonId = request.SeasonId,
                BayftId = request.BayftId,
                Amount = request.Amount,
                Description = request.Description,
                CostDate = DateOnly.FromDateTime(DateTime.UtcNow),
                RecordedAt = DateTime.UtcNow
            };

            await _agriRepo.AddCostAsync(cost, ct);
            await _uow.SaveChangesAsync(ct);

            return cost.Id;
        }
    }
}

using System; using System.Collections.Generic; using System.Threading; using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory; using FriendPeanut.Domain.Exceptions; using FriendPeanut.Domain.Repositories; using FriendPeanut.Application.Common.Transactions;
namespace FriendPeanut.Application.Services {
    public record StageInputRequest(Guid StageId, Guid WarehouseId, Guid ItemId, decimal Quantity, string LotNumber);
    public interface IStageInputService { Task<Guid> RecordAsync(StageInputRequest request, CancellationToken ct); }
    public class StageInputService : IStageInputService {
        private readonly IStockRepository _stockRepo; private readonly IUnitOfWork _uow; private readonly IAtomicPostingKernel _atomicKernel;
        public StageInputService(IStockRepository stockRepo, IUnitOfWork uow, IAtomicPostingKernel atomicKernel) {
            _stockRepo = stockRepo; _uow = uow; _atomicKernel = atomicKernel;
        }
        public async Task<Guid> RecordAsync(StageInputRequest request, CancellationToken ct) {
            if (request.WarehouseId == Guid.Empty || request.ItemId == Guid.Empty) throw new DomainException("AGR-05: معرف المخزن والصنف مطلوبان");
            await _uow.BeginTransactionAsync(ct);
            try {
                var doc = new StockDocument(Guid.NewGuid(), StockDocumentType.Issue, request.StageId, "STAGE-INPUT", request.WarehouseId, DateOnly.FromDateTime(DateTime.UtcNow));
                doc.Lines.Add(new StockDocumentLine(doc.Id, request.ItemId, request.Quantity));
                await _stockRepo.AddAsync(doc, ct);
                await _uow.SaveChangesAsync(ct);
                await _atomicKernel.PostDocumentAsync(doc.Id, ct); // AGR-05: Atomic Posting
                await _uow.CommitTransactionAsync(ct);
                return doc.Id;
            } catch { await _uow.RollbackTransactionAsync(ct); throw; }
        }
    }
}

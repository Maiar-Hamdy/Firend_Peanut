using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Features.MasterData.SeedMasterData;

public class SeedMasterDataHandler
{
    private readonly IRepository<Warehouse> _warehouseRepo;
    private readonly IRepository<Item> _itemRepo;
    private readonly IUnitOfWork _unitOfWork;

    public SeedMasterDataHandler(IRepository<Warehouse> warehouseRepo, IRepository<Item> itemRepo, IUnitOfWork unitOfWork)
    {
        _warehouseRepo = warehouseRepo;
        _itemRepo = itemRepo;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<bool>> HandleAsync(SeedMasterDataCommand command, CancellationToken ct)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            // Warehouse constructor: Warehouse(Guid id, string code, string nameAr)
            var warehouses = new[]
            {
                new { Code = "WH-MAIN", NameAr = "المخزن الرئيسي" },
                new { Code = "WH-F1", NameAr = "مخزن مصنع 1 (الفرز)" },
                new { Code = "WH-F2", NameAr = "مخزن مصنع 2 (التقشير)" },
                new { Code = "WH-AGRI", NameAr = "المخزن الزراعي" }
            };

            foreach (var whData in warehouses)
            {
                var existing = await _warehouseRepo.ListAsync(w => w.Code == whData.Code, ct);
                if (!existing.Any())
                {
                    var warehouse = new Warehouse(Guid.NewGuid(), whData.Code, whData.NameAr);
                    await _warehouseRepo.AddAsync(warehouse, ct);
                }
            }

            // Item constructor: Item(Guid id, string code, string nameAr, Guid categoryId)
            var seedItem = new Item(Guid.NewGuid(), "SEED-001", "فول سوداني خام", Guid.Empty);
            var existingItem = await _itemRepo.ListAsync(i => i.Code == seedItem.Code, ct);
            if (!existingItem.Any())
            {
                await _itemRepo.AddAsync(seedItem, ct);
            }

            await _unitOfWork.SaveChangesAsync(ct);
            await _unitOfWork.CommitTransactionAsync(ct);
            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(ct);
            return Result<bool>.Failure(ex.Message);
        }
    }
}

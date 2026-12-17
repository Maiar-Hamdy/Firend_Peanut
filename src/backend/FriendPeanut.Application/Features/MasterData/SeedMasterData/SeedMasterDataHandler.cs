using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.MasterData.SeedMasterData;

public record SeedMasterDataCommand;

public class SeedMasterDataHandler : ICommandHandler<SeedMasterDataCommand, Result<bool>>
{
    private readonly IRepository<Warehouse> _warehouseRepo;
    private readonly IRepository<Item> _itemRepo;

    public SeedMasterDataHandler(IRepository<Warehouse> warehouseRepo, IRepository<Item> itemRepo)
    {
        _warehouseRepo = warehouseRepo;
        _itemRepo = itemRepo;
    }

    public async Task<Result<bool>> HandleAsync(SeedMasterDataCommand command, CancellationToken cancellationToken)
    {
        var fixedWarehouses = new[] { 
            ("Main Warehouse", "MAIN"), 
            ("Peeling Warehouse", "PEEL"), 
            ("Al Oweinat Warehouse", "OWEINAT"), 
            ("Factory 1 Storage", "F1") 
        };
        
        var existingWarehouses = await _warehouseRepo.GetAllAsync(cancellationToken);
        
        foreach (var (name, code) in fixedWarehouses)
        {
            if (!existingWarehouses.Any(w => w.Code == code))
            {
                var warehouse = new Warehouse(Guid.NewGuid(), name, code);
                await _warehouseRepo.AddAsync(warehouse, cancellationToken);
            }
        }

        var seedItems = new[] { "Raw Peanut Grade A", "Raw Peanut Grade B", "Peeled Peanut", "Packaged Peanut 1KG" };
        var existingItems = await _itemRepo.GetAllAsync(cancellationToken);
        
        foreach (var itemName in seedItems)
        {
            if (!existingItems.Any(i => i.Name == itemName))
            {
                var item = new Item(Guid.NewGuid(), itemName, "PEANUT");
                await _itemRepo.AddAsync(item, cancellationToken);
            }
        }

        return Result<bool>.Success(true);
    }
}

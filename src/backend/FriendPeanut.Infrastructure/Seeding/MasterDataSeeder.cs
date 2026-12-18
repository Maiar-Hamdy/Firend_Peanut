using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Production;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Seeding
{
    public class MasterDataSeeder
    {
        private readonly FriendPeanutDbContext _dbContext;
        public MasterDataSeeder(FriendPeanutDbContext dbContext) => _dbContext = dbContext;

        public async Task SeedAsync()
        {
            if (await _dbContext.Set<Warehouse>().AnyAsync()) return;

            // MD-08: 4 Fixed Operating Warehouses
            var operating = new List<Warehouse>
            {
                new Warehouse(Guid.Parse("11111111-1111-1111-1111-111111111101"), "WH-MAIN", "المخزن الرئيسي"),
                new Warehouse(Guid.Parse("11111111-1111-1111-1111-111111111104"), "WH-F1-OUT", "مخزن مصنع الفرز"),
                new Warehouse(Guid.Parse("11111111-1111-1111-1111-111111111105"), "WH-F2-OUT", "مخزن مصنع التقشير"),
                new Warehouse(Guid.Parse("11111111-1111-1111-1111-111111111106"), "WH-F3-OUT", "مخزن مصنع التكسير")
            };
            await _dbContext.Set<Warehouse>().AddRangeAsync(operating);

            // MD-08: 2 Agricultural Warehouses
            var agri = new List<Warehouse>
            {
                new Warehouse(Guid.Parse("11111111-1111-1111-1111-111111111102"), "WH-AW-01", "مخزن زراعي 1"),
                new Warehouse(Guid.Parse("11111111-1111-1111-1111-111111111103"), "WH-AW-02", "مخزن زراعي 2")
            };
            await _dbContext.Set<Warehouse>().AddRangeAsync(agri);

            var factories = new List<Factory>
            {
                new Factory(Guid.Parse("22222222-2222-2222-2222-222222222201"), "F1", "مصنع الفرز والتعبئة"),
                new Factory(Guid.Parse("22222222-2222-2222-2222-222222222202"), "F2", "مصنع التقشير"),
                new Factory(Guid.Parse("22222222-2222-2222-2222-222222222203"), "F3", "مصنع التكسير")
            };
            await _dbContext.Set<Factory>().AddRangeAsync(factories);

            // MD-05: 54 Approved Items
            var items = new List<Item>();
            var categories = new[] { "RAW", "SORTED", "PEELED", "CRACKED", "WASTE", "PACKAGED" };
            for (int i = 1; i <= 54; i++)
            {
                var cat = categories[(i - 1) % categories.Length];
                var item = new Item(Guid.NewGuid(), $"صنف {cat} رقم {i}", $"ITEM-{cat}-{i:D3}");
                item.Approve(); // MD-05: Explicit Approval
                items.Add(item);
            }
            await _dbContext.Set<Item>().AddRangeAsync(items);

            // 21 Run Definitions
            var runs = new List<RunDefinition>();
            for (int i = 1; i <= 10; i++) runs.Add(new RunDefinition($"F1-SORT-{i:D2}", $"فرز {i}", "F1", items[0].Id, items[10+i-1].Id, items[50].Id, 90m - (i * 0.5m)));
            for (int i = 1; i <= 5; i++) runs.Add(new RunDefinition($"F2-PEEL-{i:D2}", $"تقشير {i}", "F2", items[10].Id, items[20+i-1].Id, items[51].Id, 95m - (i * 0.3m)));
            for (int i = 1; i <= 6; i++) runs.Add(new RunDefinition($"F3-CRACK-{i:D2}", $"تكسير {i}", "F3", items[20].Id, items[30+i-1].Id, items[52].Id, 88m - (i * 0.4m)));
            await _dbContext.Set<RunDefinition>().AddRangeAsync(runs);

            await _dbContext.SaveChangesAsync();
        }
    }
}

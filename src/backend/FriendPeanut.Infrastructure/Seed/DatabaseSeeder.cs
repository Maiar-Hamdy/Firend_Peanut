using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.MasterData;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Infrastructure.Seed;

public class DatabaseSeeder
{
    private readonly FriendPeanutDbContext _dbContext;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(FriendPeanutDbContext dbContext, ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Starting database seeding...");
        try
        {
            await SeedUnitsAsync();
            await _dbContext.SaveChangesAsync();
            await SeedCategoriesAsync();
            await SeedWarehousesAsync();
            await SeedFactoriesAsync();
            await SeedCostCentersAsync();
            await _dbContext.SaveChangesAsync();
            await SeedItemsAsync();
            await SeedAdminUserAsync();

            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("✅ Database seeding completed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database seeding failed.");
        }
    }

    private async Task SeedUnitsAsync()
    {
        // Each unit has its own conversion dimension. BAG/ROLL/PACK are deliberately not convertible to
        // mass or count: no bag weight is guessed (CAT-03/CAT-04); a real conversion needs approved data.
        var wanted = new[]
        {
            new Unit(Guid.Parse("11111111-1111-1111-1111-111111111111"), "KG", "كيلوجرام", "MASS", 1m),
            new Unit(Guid.Parse("22222222-2222-2222-2222-222222222222"), "TON", "طن", "MASS", 1000m),
            new Unit(Guid.Parse("12121212-1212-1212-1212-121212121212"), "GRAM", "جرام", "MASS", 0.001m),
            new Unit(Guid.Parse("33333333-3333-3333-3333-333333333333"), "PCS", "عدد", "COUNT", 1m),
            new Unit(Guid.Parse("13131313-1313-1313-1313-131313131313"), "DOZEN", "دزينة", "COUNT", 12m),
            new Unit(Guid.Parse("44444444-4444-4444-4444-444444444444"), "LTR", "لتر", "VOLUME", 1m),
            new Unit(Guid.Parse("14141414-1414-1414-1414-141414141414"), "ML", "مليلتر", "VOLUME", 0.001m),
            new Unit(Guid.Parse("15151515-1515-1515-1515-151515151515"), "BAG", "شكارة", "BAG", 1m),
            new Unit(Guid.Parse("16161616-1616-1616-1616-161616161616"), "ROLL", "لفة", "ROLL", 1m),
            new Unit(Guid.Parse("17171717-1717-1717-1717-171717171717"), "PACK", "باكت", "PACK", 1m),
        };

        var existingCodes = await _dbContext.Units.AsNoTracking().Select(unit => unit.Code).ToListAsync();
        var missing = wanted.Where(unit => !existingCodes.Contains(unit.Code)).ToList();
        if (missing.Count == 0) return;

        _dbContext.Units.AddRange(missing);
        _logger.LogInformation("  ↳ Seeded {Count} units", missing.Count);
    }

    private async Task SeedCategoriesAsync()
    {
        if (await _dbContext.ItemCategories.AnyAsync()) return;
        _dbContext.ItemCategories.AddRange(
            new ItemCategory(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), "RAW", "مواد خام"),
            new ItemCategory(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), "FG", "منتج تام")
        );
        _logger.LogInformation("  ↳ Seeded Categories");
    }

    private async Task SeedWarehousesAsync()
    {
        // CAT-01: the six approved warehouses RM/MZ/MK/DS/AW/PK, keyed by immutable code.
        var existingCodes = await _dbContext.Warehouses.AsNoTracking().Select(warehouse => warehouse.Code).ToListAsync();
        var missing = FixedCatalog.Warehouses
            .Where(seed => !existingCodes.Contains(seed.Code))
            .Select(seed => new Warehouse(Guid.NewGuid(), seed.Code, seed.NameAr))
            .ToList();
        if (missing.Count == 0) return;

        _dbContext.Warehouses.AddRange(missing);
        _logger.LogInformation("  ↳ Seeded {Count} warehouses", missing.Count);
    }

    private async Task SeedFactoriesAsync()
    {
        // CAT-01: three factories (1 sorting, 2 peeling/mashing, 3 cracking/dash).
        var seeds = new (string Code, string NameAr)[]
        {
            ("F1_SORTING", "مصنع 1 - المفروز"),
            ("F2_PEELING", "مصنع 2 - المفروك"),
        };
        var existingCodes = await _dbContext.Set<Factory>().AsNoTracking().Select(factory => factory.Code).ToListAsync();
        var missing = seeds
            .Where(seed => !existingCodes.Contains(seed.Code))
            .Select(seed => new Factory(Guid.NewGuid(), seed.Code, seed.NameAr))
            .ToList();
        if (missing.Count == 0) return;

        _dbContext.Set<Factory>().AddRange(missing);
        _logger.LogInformation("  ↳ Seeded {Count} factories", missing.Count);
    }

    private async Task SeedCostCentersAsync()
    {
        if (await _dbContext.CostCenters.AnyAsync()) return;
        _dbContext.CostCenters.AddRange(
            new CostCenter(Guid.Parse("30303030-3030-3030-3030-303030303030"), "CC-AGRI", "التكاليف الزراعية", "التكاليف الزراعية"),
            new CostCenter(Guid.Parse("40404040-4040-4040-4040-404040404040"), "CC-FACT1", "مصنع 1 - الفرز", "مصنع 1 - الفرز")
        );
        _logger.LogInformation("  ↳ Seeded Cost Centers");
    }

    private async Task SeedItemsAsync()
    {
        // CAT-02: the fixed 54-item catalog with immutable codes. Retired codes are never inserted.
        var unitIdsByCode = await _dbContext.Units.AsNoTracking().ToDictionaryAsync(unit => unit.Code, unit => unit.Id);
        var existingCodes = await _dbContext.Items.AsNoTracking().Select(item => item.Code).ToListAsync();

        var missing = new List<Item>();
        foreach (var seed in FixedCatalog.Items)
        {
            if (FixedCatalog.IsRetired(seed.Code) || existingCodes.Contains(seed.Code)) continue;

            var item = new Item(Guid.NewGuid(), seed.NameAr, seed.Code)
            {
                BaseUnitId = unitIdsByCode.TryGetValue(CatalogUnitToSystemUnit(seed.UnitCode), out var unitId) ? unitId : null,
            };
            item.Approve();
            missing.Add(item);
        }

        if (missing.Count == 0) return;
        _dbContext.Items.AddRange(missing);
        _logger.LogInformation("  ↳ Seeded {Count} catalog items", missing.Count);
    }

    private static string CatalogUnitToSystemUnit(string catalogUnitCode) => catalogUnitCode switch
    {
        "COUNT" => "PCS",
        "L" => "LTR",
        _ => catalogUnitCode,
    };

    private async Task SeedAdminUserAsync()
    {
        if (await _dbContext.AppUsers.AnyAsync()) return;
        // Constructor: AppUser(Guid id, short status, string username, string email)
        _dbContext.AppUsers.Add(new AppUser(
            Guid.Parse("99999999-9999-9999-9999-999999999999"),
            (short)1,
            "admin",
            "admin@friendpeanut.local"
        ));
        _logger.LogInformation("  ↳ Seeded Admin User");
    }
}








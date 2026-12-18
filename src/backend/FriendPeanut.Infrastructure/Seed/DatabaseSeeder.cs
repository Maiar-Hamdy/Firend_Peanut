using System;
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
            await SeedCategoriesAsync();
            await SeedWarehousesAsync();
            await SeedCostCentersAsync();
            await SeedItemsAsync();
            await SeedAdminUserAsync();

            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("✅ Database seeding completed successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during database seeding: {Message}", ex.Message);
        }
    }

            private async Task SeedUnitsAsync()
    {
        if (await _dbContext.Units.AnyAsync()) return;
        _dbContext.Units.AddRange(
            // MASS dimension: base unit = KG (factor = 1)
            new Unit(Guid.Parse("11111111-1111-1111-1111-111111111111"), "KG", "كيلوجرام", "MASS", 1m),
            new Unit(Guid.Parse("22222222-2222-2222-2222-222222222222"), "TON", "طن", "MASS", 1000m),
            new Unit(Guid.Parse("12121212-1212-1212-1212-121212121212"), "GRAM", "جرام", "MASS", 0.001m),
            // COUNT dimension: base unit = PCS (factor = 1)
            new Unit(Guid.Parse("33333333-3333-3333-3333-333333333333"), "PCS", "قطعة", "COUNT", 1m),
            new Unit(Guid.Parse("13131313-1313-1313-1313-131313131313"), "DOZEN", "دزينة", "COUNT", 12m),
            // VOLUME dimension: base unit = LTR (factor = 1)
            new Unit(Guid.Parse("44444444-4444-4444-4444-444444444444"), "LTR", "لتر", "VOLUME", 1m),
            new Unit(Guid.Parse("14141414-1414-1414-1414-141414141414"), "ML", "مليلتر", "VOLUME", 0.001m)
        );
        _logger.LogInformation("  ↳ Seeded 7 Units with conversion factors");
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
        if (await _dbContext.Warehouses.AnyAsync()) return;
        _dbContext.Warehouses.AddRange(
            new Warehouse(Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"), "WH-RAW", "مخزن المواد الخام"),
            new Warehouse(Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff"), "WH-FG", "مخزن المنتج التام")
        );
        _logger.LogInformation("  ↳ Seeded Warehouses");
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
        if (await _dbContext.Items.AnyAsync()) return;
        var rawCatId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var fgCatId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var kgUnitId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _dbContext.Items.AddRange(
            new Item(Guid.Parse("a1a1a1a1-a1a1-a1a1-a1a1-a1a1a1a1a1a1"), "PEANUT-RAW", "فول سوداني خام", rawCatId),
            new Item(Guid.Parse("a2a2a2a2-a2a2-a2a2-a2a2-a2a2a2a2a2a2"), "PEANUT-GRADE1", "فول سوداني درجة أولى", fgCatId)
        );
        _logger.LogInformation("  ↳ Seeded Items");
    }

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





using FriendPeanut.Infrastructure.Services;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Services;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FriendPeanut.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FriendPeanutDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"), 
                b => b.MigrationsAssembly("FriendPeanut.Infrastructure")));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<FriendPeanutDbContext>());
        services.AddScoped<IUnitOfWork, FriendPeanut.Infrastructure.UnitOfWork.UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        
        // Master Data & Core Repositories
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IMasterDataRepository, MasterDataRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStockBalanceRepository, StockBalanceRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<IAgricultureRepository, AgricultureRepository>();
        services.AddScoped<IProductionRepository, ProductionRepository>();
        services.AddScoped<FriendPeanut.Domain.Abstractions.IReportRepository, AdvancedReportRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        
        // Atomic Posting Kernel (INV-02, INV-03, INV-07, INV-13)
        services.AddScoped<IAtomicPostingKernel, AtomicPostingKernel>();

        services.AddTransient<FriendPeanut.Infrastructure.Seed.DatabaseSeeder>();

        return services;
    }
}

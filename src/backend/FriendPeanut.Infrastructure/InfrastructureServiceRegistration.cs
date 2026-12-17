using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Infrastructure.Seed;

namespace FriendPeanut.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Host=localhost;Port=5433;Database=friend_peanut;Username=postgres;Password=admin";

        services.AddDbContext<FriendPeanutDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(3, System.TimeSpan.FromSeconds(5), null);
            }));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        
        // Specific Repositories
        services.AddScoped<IStockBalanceRepository, StockBalanceRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        // Identity Stores
        services.AddScoped<IUserAccountStore, UserAccountStore>();
        services.AddScoped<ISessionStore, SessionStore>();

        // Seeder
        services.AddScoped<DatabaseSeeder>();

        return services;
    }
}

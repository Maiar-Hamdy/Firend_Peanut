using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using FriendPeanut.Application.Common.Abstractions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Infrastructure.Repositories;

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
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: System.TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            }));

        // Register Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Register Generic Repository
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        // Register Specific Repositories
        services.AddScoped<IStockBalanceRepository, StockBalanceRepository>();
        services.AddScoped<IDocumentRepository, DocumentRepository>();

        // Register Identity Stores
        services.AddScoped<IUserAccountStore, UserAccountStore>();
        services.AddScoped<ISessionStore, SessionStore>();

        return services;
    }
}

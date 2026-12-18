using FriendPeanut.Infrastructure.Services;
using FriendPeanut.Application.Interfaces;
using System;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Domain.Abstractions;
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
        
        services.AddScoped<IItemRepository, ItemRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStockBalanceRepository, StockBalanceRepository>();
        services.AddScoped<FriendPeanut.Domain.Abstractions.IReportRepository, AdvancedReportRepository>();
                services.AddTransient<FriendPeanut.Infrastructure.Seed.DatabaseSeeder>();

        return services;
    }
}














using System;
using System.IO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FriendPeanut.Infrastructure;

/// <summary>
/// Provides a way for EF Core Tools to create the DbContext at design time
/// without needing to run the full Program.cs (which avoids Swashbuckle hosting errors).
/// </summary>
public class FriendPeanutDbContextFactory : IDesignTimeDbContextFactory<FriendPeanutDbContext>
{
    public FriendPeanutDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FriendPeanutDbContext>();

        // Navigate to the API project to read appsettings.json
        var basePath = Directory.GetCurrentDirectory();
        var configPath = Path.Combine(basePath, "src", "backend", "FriendPeanut.Api", "appsettings.json");
        
        // Fallback if running from a different directory
        if (!File.Exists(configPath))
        {
            configPath = Path.Combine(basePath, "..", "FriendPeanut.Api", "appsettings.json");
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile(configPath, optional: true, reloadOnChange: false)
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Host=localhost;Port=5433;Database=friend_peanut;Username=postgres;Password=admin";

        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
        {
            npgsqlOptions.MigrationsAssembly(typeof(FriendPeanutDbContext).Assembly.FullName);
        });

        return new FriendPeanutDbContext(optionsBuilder.Options);
    }
}

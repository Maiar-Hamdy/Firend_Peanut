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

        var basePath = Directory.GetCurrentDirectory();
        var configPath = Path.Combine(basePath, "src", "backend", "FriendPeanut.Api", "appsettings.json");
        if (!File.Exists(configPath))
        {
            configPath = Path.Combine(basePath, "..", "FriendPeanut.Api", "appsettings.json");
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile(configPath, optional: true, reloadOnChange: false)
            .Build();

        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection must be set via environment variable (ConnectionStrings__DefaultConnection) or configuration for design-time EF commands.");
        }

        optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
        {
            npgsqlOptions.MigrationsAssembly(typeof(FriendPeanutDbContext).Assembly.FullName);
        });

        return new FriendPeanutDbContext(optionsBuilder.Options);
    }
}

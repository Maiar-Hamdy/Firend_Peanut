using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Infrastructure;

namespace FriendPeanut.PostgreSql.IntegrationTests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration to override the connection string
            var descriptor = services.SingleOrDefault(d => 
                d.ServiceType == typeof(DbContextOptions<FriendPeanutDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Add DbContext with the correct Docker connection string
            services.AddDbContext<FriendPeanutDbContext>(options =>
            {
                options.UseNpgsql("Host=localhost;Port=5433;Database=friend_peanut;Username=postgres;Password=NewPassword123!");
            });
        });
    }
}

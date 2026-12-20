using System;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FriendPeanut.PostgreSql.IntegrationTests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestAuthScheme = "IntegrationTest";
    public const string TestUserHeader = "X-Test-User-Id";
    public static readonly Guid TestUserId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly SemaphoreSlim TestIdentitySeedLock = new(1, 1);

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration to override the connection string.
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<FriendPeanutDbContext>));
            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            var testConnection = Environment.GetEnvironmentVariable("FP_PG_TEST_CONNECTION")
                ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Set FP_PG_TEST_CONNECTION or ConnectionStrings__DefaultConnection to run PostgreSQL integration tests.");
            services.AddDbContext<FriendPeanutDbContext>(options =>
                options.UseNpgsql(
                    testConnection,
                    b => b.MigrationsAssembly("FriendPeanut.Infrastructure")));

            // Integration tests exercise authenticated endpoints. The test-only
            // scheme sets a real user id; permission checks read current server
            // state from the authorization stores, so this does not bypass policy.
            services.AddAuthentication(TestAuthScheme)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthScheme, _ => { });

            // The API seeder swallows schema errors. Integration tests must fail
            // loudly if migrations were not applied to the test database.
            services.AddSingleton<IStartupFilter, DatabaseMigrationStartupFilter>();
        });
    }

    private sealed class DatabaseMigrationStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            using var scope = app.ApplicationServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FriendPeanutDbContext>();
            db.Database.Migrate();
            SeedTestIdentityAsync(db).GetAwaiter().GetResult();
            next(app);
        };

        private static async Task SeedTestIdentityAsync(FriendPeanutDbContext db)
        {
            await TestIdentitySeedLock.WaitAsync();
            try
            {
                if (!await db.Set<User>().AnyAsync(u => u.Id == TestUserId))
                {
                    db.Set<User>().Add(new User(
                        TestUserId,
                        $"integration-{TestUserId:N}@test.local",
                        "integration-test-hash"));
                }

                var roleId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
                var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
                if (role is null)
                {
                    role = new Role(roleId, "integration-test", "Integration test role");
                    db.Roles.Add(role);
                }

                if (!await db.UserRoles.AnyAsync(ur => ur.UserId == TestUserId && ur.RoleId == roleId))
                {
                    db.UserRoles.Add(new UserRole(TestUserId, roleId));
                }

                string[] permissionNames =
                [
                    .. PermissionCatalog.All,
                    "reports.view",
                    "stock.count.create",
                    "agriculture.harvest.receive"
                ];

                foreach (var permissionName in permissionNames.Distinct())
                {
                    var permission = await db.Permissions.FirstOrDefaultAsync(p => p.Code == permissionName);
                    if (permission is null)
                    {
                        permission = new Permission(Guid.NewGuid(), permissionName, permissionName);
                        db.Permissions.Add(permission);
                        await db.SaveChangesAsync();
                    }

                    if (!await db.RolePermissions.AnyAsync(rp =>
                            rp.RoleId == roleId && rp.PermissionId == permission.Id))
                    {
                        db.RolePermissions.Add(new RolePermission(Guid.NewGuid(), roleId, permission.Id));
                    }
                }

                await db.SaveChangesAsync();
            }
            finally
            {
                TestIdentitySeedLock.Release();
            }
        }
    }

    private sealed class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var userId = TestUserId;
            if (Context.Request.Headers.TryGetValue(TestUserHeader, out var overrideId)
                && Guid.TryParse(overrideId.ToString(), out var parsed))
            {
                userId = parsed;
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim("session_id", Guid.NewGuid().ToString())
            };
            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
        }
    }
}

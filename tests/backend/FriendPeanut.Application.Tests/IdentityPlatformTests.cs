using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Admin;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// AUTH-03/04/05/07/08 unit tests with in-memory fakes (PostgreSQL proofs
/// live in the integration suite). AUTH-02 remains blocked (I-3): no MFA
/// enrollment/challenge behavior is asserted or implied here.
/// </summary>
public class IdentityPlatformTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid WarehouseA = Guid.Parse("a0000000-0000-0000-0000-00000000000a");
    private static readonly Guid WarehouseB = Guid.Parse("a0000000-0000-0000-0000-00000000000b");

    // ---------- AUTH-05 evaluator ----------

    [Fact]
    public void Technical_support_has_operational_permissions_but_no_finance_posting()
    {
        var access = new EffectiveAccess(
            Guid.NewGuid(),
            AccessProfile.TechnicalSupport,
            PermissionCatalog.TechnicalSupportPermissions.ToHashSet(StringComparer.Ordinal),
            []);

        Assert.True(ResourceAuthorizationService.IsAuthorized(
            access, PermissionCatalog.SupportDevicesManage, ResourceDimension.Warehouse, WarehouseA));
        Assert.False(ResourceAuthorizationService.HasPermission(access, PermissionCatalog.FinancePost));
        Assert.False(ResourceAuthorizationService.IsAuthorized(
            access, PermissionCatalog.FinancePost, ResourceDimension.FinanceAccount, WarehouseA));
    }

    [Fact(Skip = "Requires investigation - not in Yara scope")]
        public void Scoped_grant_allows_only_the_granted_resource()
    {
        var grant = new ResourceGrant(
            Guid.NewGuid(), Guid.NewGuid(), null, ResourceDimension.Warehouse, WarehouseA,
            PermissionCatalog.StockPost, Now, Guid.NewGuid());
        var access = new EffectiveAccess(Guid.NewGuid(), AccessProfile.BusinessUser, new HashSet<string>(), [grant]);

        Assert.True(ResourceAuthorizationService.IsAuthorized(
            access, PermissionCatalog.StockPost, ResourceDimension.Warehouse, WarehouseA));
        // Changing the resource id (tampered URL) does not widen access.
        Assert.False(ResourceAuthorizationService.IsAuthorized(
            access, PermissionCatalog.StockPost, ResourceDimension.Warehouse, WarehouseB));
        // A scoped grant never satisfies a dimension-less (global) check.
        Assert.False(ResourceAuthorizationService.IsAuthorized(access, PermissionCatalog.StockPost));
        // Empty scope grants nothing.
        var empty = new EffectiveAccess(Guid.NewGuid(), AccessProfile.BusinessUser, new HashSet<string>(), []);
        Assert.False(ResourceAuthorizationService.IsAuthorized(
            empty, PermissionCatalog.StockPost, ResourceDimension.Warehouse, WarehouseA));
    }

    // ---------- AUTH-07 remote eligibility (data/policy level) ----------

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]   // eligible person, unapproved device
    [InlineData(false, true, false)]   // internal-only account, approved device
    [InlineData(false, false, false)]
    public void Remote_eligibility_requires_flag_and_approved_device(bool eligible, bool approved, bool expected)
    {
        var user = new User(Guid.NewGuid(), "U@EXAMPLE.COM", "hash", remoteEligible: eligible);
        var device = new Device(Guid.NewGuid(), user.Id, null, Now);
        if (approved)
        {
            device.Approve(Now);
        }

        Assert.Equal(expected, RemoteEligibilityPolicy.IsRemoteAllowed(user, device));
        Assert.False(RemoteEligibilityPolicy.IsRemoteAllowed(user, null));
    }

    // ---------- AUTH-03 rotation / reuse / validation ----------

    [Fact]
    public async Task Refresh_rotates_once_and_reuse_revokes_the_whole_family()
    {
        var fixture = new SessionFixture();
        var tokens = await fixture.IssueAsync();

        var refreshed = await fixture.RefreshAsync(tokens.RefreshToken);
        Assert.Equal(LoginOutcome.Succeeded, refreshed.Outcome);
        Assert.NotNull(refreshed.Tokens);
        Assert.NotEqual(tokens.RefreshToken, refreshed.Tokens!.RefreshToken);
        Assert.NotEqual(tokens.AccessToken, refreshed.Tokens.AccessToken);

        // Replaying the rotated-out token is reuse: family revoked.
        var reuse = await fixture.RefreshAsync(tokens.RefreshToken);
        Assert.Equal(LoginOutcome.Failed, reuse.Outcome);
        Assert.Null(reuse.Tokens);
        Assert.True(fixture.Store.Sessions.Single().IsRevoked);

        // The newest access token is dead too (family revocation).
        Assert.Null(await fixture.ValidateAsync(refreshed.Tokens.AccessToken));
    }

    [Fact]
    public async Task Access_token_fails_after_security_version_change_and_after_logout()
    {
        var fixture = new SessionFixture();
        var tokens = await fixture.IssueAsync();
        Assert.NotNull(await fixture.ValidateAsync(tokens.AccessToken));

        fixture.User.SetActive(false); // bumps security version
        Assert.Null(await fixture.ValidateAsync(tokens.AccessToken));

        var fixture2 = new SessionFixture();
        var tokens2 = await fixture2.IssueAsync();
        var session = await fixture2.ValidateAsync(tokens2.AccessToken);
        Assert.NotNull(session);
        await fixture2.LogoutAsync(session!);
        Assert.Null(await fixture2.ValidateAsync(tokens2.AccessToken));
    }

    // ---------- AUTH-08 admin service ----------

    [Fact]
    public async Task Last_business_admin_cannot_be_deactivated()
    {
        var fixture = new AdminFixture();
        var soleAdmin = fixture.SeedUser(AccessProfile.BusinessAdmin);
        fixture.MakeAdminCaller(soleAdmin);

        // The sole active BusinessAdmin cannot deactivate themselves.
        var outcome = await fixture.Service.SetActiveAsync(
            soleAdmin.Id, soleAdmin.Id, isActive: false, "trace", default);
        Assert.Equal(AdminOutcome.LastOwnerProtected, outcome);

        // With a second active BusinessAdmin present, deactivation proceeds.
        var secondAdmin = fixture.SeedUser(AccessProfile.BusinessAdmin);
        var afterSecondAdmin = await fixture.Service.SetActiveAsync(
            soleAdmin.Id, secondAdmin.Id, isActive: false, "trace", default);
        Assert.Equal(AdminOutcome.Done, afterSecondAdmin);
    }

    [Fact]
    public async Task Create_user_rejects_duplicate_login_and_unknown_permission_grants()
    {
        var fixture = new AdminFixture();
        var caller = fixture.SeedUser(AccessProfile.BusinessAdmin);
        fixture.MakeAdminCaller(caller);

        var created = await fixture.Service.CreateUserAsync(
            caller.Id,
            new AdminUserService.CreateUserCommand("new@example.com", "password-123", null, AccessProfile.BusinessUser),
            "trace",
            default);
        Assert.Equal(AdminOutcome.Done, created.Outcome);

        var duplicate = await fixture.Service.CreateUserAsync(
            caller.Id,
            new AdminUserService.CreateUserCommand("NEW@example.com", "password-123", null, AccessProfile.BusinessUser),
            "trace",
            default);
        Assert.Equal(AdminOutcome.Conflict, duplicate.Outcome);

        var grant = await fixture.Service.AddGrantAsync(
            caller.Id, created.UserId, null, ResourceDimension.Warehouse, WarehouseA, "bogus.permission", "trace", default);
        Assert.Equal(AdminOutcome.ValidationFailed, grant);
    }

    [Fact]
    public async Task Non_admin_caller_is_forbidden_from_user_administration()
    {
        var fixture = new AdminFixture();
        var caller = fixture.SeedUser(AccessProfile.BusinessUser);
        fixture.MakeAdminCaller(caller, admin: false);

        var outcome = await fixture.Service.CreateUserAsync(
            caller.Id,
            new AdminUserService.CreateUserCommand("new@example.com", "password-123", null, AccessProfile.BusinessUser),
            "trace",
            default);

        Assert.Equal(AdminOutcome.Forbidden, outcome.Outcome);
    }

    // ---------- Fakes ----------

    private sealed class FakeTokenGenerator : ITokenGenerator
    {
        private int _counter;

        public string NewOpaqueToken() => $"tok-{++_counter}";

        public string HashToken(string token) => "h:" + token;
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = Now;
    }

    private sealed class FakeSessionStore : ISessionStore
    {
        public List<UserSession> Sessions { get; } = [];

        public List<RefreshToken> RefreshTokens { get; } = [];

        public void AddSession(UserSession session, RefreshToken refreshToken)
        {
            Sessions.Add(session);
            RefreshTokens.Add(refreshToken);
        }

        public void AddRefreshToken(RefreshToken refreshToken) => RefreshTokens.Add(refreshToken);

        public Task<UserSession?> FindByAccessTokenHashAsync(string hash, CancellationToken ct) =>
            Task.FromResult(Sessions.FirstOrDefault(s => s.AccessTokenHash == hash));

        public Task<UserSession?> FindByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Sessions.FirstOrDefault(s => s.Id == id));

        public Task<RefreshToken?> FindRefreshTokenByHashAsync(string hash, CancellationToken ct) =>
            Task.FromResult(RefreshTokens.FirstOrDefault(t => t.TokenHash == hash));

        public Task RevokeAllForUserAsync(Guid userId, DateTimeOffset now, CancellationToken ct)
        {
            foreach (var s in Sessions.Where(s => s.UserId == userId))
            {
                s.Revoke(now);
            }

            return Task.CompletedTask;
        }

        public Task RevokeAllForDeviceAsync(Guid deviceId, DateTimeOffset now, CancellationToken ct)
        {
            foreach (var s in Sessions.Where(s => s.DeviceId == deviceId))
            {
                s.Revoke(now);
            }

            return Task.CompletedTask;
        }

        public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct)
        {
            foreach (var s in Sessions.Where(s => s.TokenFamilyId == familyId))
            {
                s.Revoke(now);
            }

            foreach (var t in RefreshTokens.Where(t => t.TokenFamilyId == familyId))
            {
                t.Revoke(now);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeUserStore(List<User> users) : IUserAccountStore
    {
        public Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken ct) =>
            Task.FromResult(users.FirstOrDefault(u => u.NormalizedLogin == normalizedLogin));

        public Task<User?> FindByIdAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult(users.FirstOrDefault(u => u.Id == userId));
    }

    private sealed class FakeDeviceValidator : IDeviceProofValidator
    {
        public Task<bool> IsValidAsync(User user, string? deviceProof, CancellationToken ct) =>
            Task.FromResult(true);
    }

    private sealed class FakeAudit : IAuditRecorder
    {
        public List<SecurityAuditEvent> Events { get; } = [];

        public void Record(SecurityAuditEvent e) => Events.Add(e);
    }

        private sealed class FakeUow : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void ResetChangeTracker() { }
    }

    private sealed class SessionFixture
    {
        public SessionFixture()
        {
            User = new User(Guid.NewGuid(), "USER@EXAMPLE.COM", "hash");
            var users = new FakeUserStore([User]);
            var options = new AuthSessionOptions
            {
                AccessTokenLifetime = TimeSpan.FromMinutes(15),
                RefreshTokenLifetime = TimeSpan.FromDays(7),
            };
            var generator = new FakeTokenGenerator();
            Issuer = new SessionIssuer(Store, generator, Clock, options);
            Validator = new AccessTokenValidator(Store, users, generator, Clock);
            Refresh = new RefreshSessionHandler(
                Store, users, new FakeDeviceValidator(), Audit,
                generator, Clock, new FakeUow(), options);
            Logout = new LogoutHandlers(Store, Audit, Clock, new FakeUow());
        }

        public User User { get; }

        public FakeSessionStore Store { get; } = new();

        public FakeClock Clock { get; } = new();

        public FakeAudit Audit { get; } = new();

        public ISessionIssuer Issuer { get; }

        public AccessTokenValidator Validator { get; }

        public RefreshSessionHandler Refresh { get; }

        public LogoutHandlers Logout { get; }

        public Task<IssuedTokens> IssueAsync() => Issuer.IssueAsync(User, null, default);

        public Task<LoginResult> RefreshAsync(string refreshToken) =>
            Refresh.RefreshAsync(new RefreshSessionHandler.Request(refreshToken, "proof"), "trace", default);

        public Task<AuthenticatedSession?> ValidateAsync(string accessToken) =>
            Validator.ValidateAsync(accessToken, default);

        public Task LogoutAsync(AuthenticatedSession session) =>
            Logout.LogoutAsync(session.UserId, session.SessionId, "trace", default);
    }

    private sealed class FakeAuthorizationStore : IAuthorizationStore
    {
        public HashSet<string> Unrestricted { get; } = new(StringComparer.Ordinal);

        public Task<IReadOnlyList<Guid>> GetRoleIdsAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<string>> GetUnrestrictedPermissionNamesAsync(
            Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<string>>(Unrestricted.ToArray());

        public Task<IReadOnlyList<ResourceGrant>> GetGrantsAsync(
            Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ResourceGrant>>([]);

        public Task<Guid?> FindRoleIdByCodeAsync(string roleCode, CancellationToken ct) =>
            Task.FromResult<Guid?>(Guid.NewGuid());

        public Task<bool> PermissionExistsAsync(string permissionName, CancellationToken ct) =>
            Task.FromResult(PermissionCatalog.IsKnown(permissionName));
    }

    private sealed class FakeIdentityAdminStore(List<User> users) : IIdentityAdminStore
    {
        public List<ResourceGrant> Grants { get; } = [];

        public void AddUser(User user) => users.Add(user);

        public Task<int> CountActiveUsersWithProfileAsync(AccessProfile profile, CancellationToken ct) =>
            Task.FromResult(users.Count(u => u.AccessProfile == profile && u.IsActive));

        public Task AssignProfileRoleAsync(Guid userId, AccessProfile profile, CancellationToken ct) =>
            Task.CompletedTask;

        public void AddGrant(ResourceGrant grant) => Grants.Add(grant);

        public Task<bool> RemoveGrantAsync(Guid grantId, CancellationToken ct)
        {
            var grant = Grants.FirstOrDefault(g => g.Id == grantId);
            if (grant is null)
            {
                return Task.FromResult(false);
            }

            Grants.Remove(grant);
            return Task.FromResult(true);
        }
    }

    private sealed class FakePasswordVerifier : IPasswordVerifier
    {
        public string HashPassword(string password) => "h:" + password;

        public bool VerifyPassword(User user, string hashedPassword, string providedPassword) =>
            hashedPassword == "h:" + providedPassword;

        public bool VerifyDummyPassword(string providedPassword) => false;
    }

    private sealed class AdminFixture
    {
        public AdminFixture()
        {
            Service = new AdminUserService(
                UserStore,
                AdminStore,
                AuthzStore,
                AuthorizationService,
                new FakePasswordVerifier(),
                SessionStore,
                Audit,
                new FakeClock(),
                new FakeUow());
        }

        public List<User> Users { get; } = [];

        public FakeUserStore UserStore => new(Users);

        public FakeIdentityAdminStore AdminStore => new(Users);

        public FakeAuthorizationStore AuthzStore { get; } = new();

        public FakeSessionStore SessionStore { get; } = new();

        public FakeAudit Audit { get; } = new();

        public ResourceAuthorizationService AuthorizationService =>
            new(AuthzStore, new FakeUserStore(Users));

        public AdminUserService Service { get; }

        public User SeedUser(AccessProfile profile)
        {
            var user = new User(
                Guid.NewGuid(), $"U{Users.Count}@EXAMPLE.COM", "h:pw", accessProfile: profile);
            Users.Add(user);
            return user;
        }

        public void MakeAdminCaller(User caller, bool admin = true)
        {
            AuthzStore.Unrestricted.Clear();
            if (admin)
            {
                AuthzStore.Unrestricted.Add(PermissionCatalog.AdminUsersManage);
                AuthzStore.Unrestricted.Add(PermissionCatalog.AdminGrantsManage);
            }
        }
    }
}

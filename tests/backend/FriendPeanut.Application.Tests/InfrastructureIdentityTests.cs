using FriendPeanut.Infrastructure;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// Infrastructure checks for AUTH-01 that need no database connection:
/// the real ASP.NET Core Identity PasswordHasher round-trip, and the EF
/// model shape (table names + unique normalized login from DATA §3).
/// Real PostgreSQL execution is covered separately and is NOT claimed here.
/// </summary>
public class InfrastructureIdentityTests
{
    [Fact]
    public void PasswordHasher_never_stores_plaintext_and_verifies_correctly()
    {
        var verifier = new PasswordHasherVerifier();
        var user = new User(Guid.NewGuid(), "USER@EXAMPLE.COM", "unused-at-construction");

        var hash = verifier.HashPassword("correct horse battery staple");

        Assert.NotEqual("correct horse battery staple", hash);
        Assert.True(verifier.VerifyPassword(user, hash, "correct horse battery staple"));
        Assert.False(verifier.VerifyPassword(user, hash, "wrong password"));
    }

    [Fact]
    public async Task Fail_closed_device_validator_rejects_every_proof_until_auth06()
    {
        var validator = new FailClosedDeviceProofValidator();
        var user = new User(Guid.NewGuid(), "USER@EXAMPLE.COM", "hash");

        Assert.False(await validator.IsValidAsync(user, null, default));
        Assert.False(await validator.IsValidAsync(user, "any-proof", default));
    }

    [Theory]
    [InlineData("not-a-valid-hash")]
    [InlineData("")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAA==")]
    public void Malformed_stored_hash_verifies_as_failure_instead_of_throwing(string malformedHash)
    {
        var verifier = new PasswordHasherVerifier();
        var user = new User(Guid.NewGuid(), "USER@EXAMPLE.COM", "placeholder-hash");

        Assert.False(verifier.VerifyPassword(user, malformedHash, "any-password"));
    }

    [Fact]
    public void Dummy_verification_always_fails()
    {
        var verifier = new PasswordHasherVerifier();

        Assert.False(verifier.VerifyDummyPassword("anything"));
        Assert.False(verifier.VerifyDummyPassword(""));
    }

    [Fact]
    public void Ef_model_maps_users_with_unique_normalized_login_and_audit_events_table()
    {
        var options = new DbContextOptionsBuilder<FriendPeanutDbContext>()
            .UseNpgsql("Host=localhost;Database=friendpeanut_model_test")
            .Options;
        using var context = new FriendPeanutDbContext(options);

        var userType = context.Model.FindEntityType(typeof(User));
        Assert.NotNull(userType);
        Assert.Equal("users", userType!.GetTableName());

        var loginIndex = userType.GetIndexes()
            .SingleOrDefault(index => index.Properties.Select(p => p.Name).SequenceEqual(["NormalizedLogin"]));
        Assert.NotNull(loginIndex);
        Assert.True(loginIndex!.IsUnique);

        var auditType = context.Model.FindEntityType(typeof(AuditEventRecord));
        Assert.NotNull(auditType);
        Assert.Equal("audit_events", auditType!.GetTableName());
    }
}


using FriendPeanut.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

/// <summary>
/// Fluent mapping for <c>users</c> (DATA §3): normalized login unique, active
/// flag, authorization/security version, lockout state. Column names follow
/// the data-model field names.
/// </summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).HasColumnName("id");
        builder.Property(user => user.NormalizedLogin).HasColumnName("normalized_login").IsRequired().HasMaxLength(256);
        builder.HasIndex(user => user.NormalizedLogin).IsUnique().HasDatabaseName("ux_users_normalized_login");
        builder.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
        builder.Property(user => user.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(user => user.MfaEnabled).HasColumnName("mfa_enabled").IsRequired();
        builder.Property(user => user.AccessProfile).HasColumnName("access_profile").HasConversion<string>().IsRequired();
        builder.Property(user => user.DisplayName).HasColumnName("display_name").HasMaxLength(256);
        builder.Property(user => user.RemoteEligible).HasColumnName("remote_eligible").IsRequired();
        builder.Property(user => user.AccessFailedCount).HasColumnName("access_failed_count").IsRequired();
        builder.Property(user => user.LockoutEndUtc).HasColumnName("lockout_end_utc");
        builder.Property(user => user.SecurityVersion).HasColumnName("security_version").IsRequired();
        // Plain bigint concurrency token, manually incremented by the Domain
        // aggregate on every mutation. NOT database-generated: a PostgreSQL
        // bigint has no rowversion-style generation, and generated-on-add
        // would omit the column from INSERT (23502 against NOT NULL).
        builder.Property(user => user.Version)
            .HasColumnName("version")
            .IsConcurrencyToken();
    }
}

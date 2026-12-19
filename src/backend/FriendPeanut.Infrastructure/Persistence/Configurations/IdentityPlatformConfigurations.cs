using FriendPeanut.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

/// <summary>Fluent mapping for <c>sessions</c> (AUTH-03; DATA Â§3).</summary>
public sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("sessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(s => s.DeviceId).HasColumnName("device_id");
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(s => s.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(s => s.TokenFamilyId).HasColumnName("token_family_id").IsRequired();
        builder.Property(s => s.AccessTokenHash).HasColumnName("access_token_hash").IsRequired();
        builder.HasIndex(s => s.AccessTokenHash).IsUnique().HasDatabaseName("ux_sessions_access_token_hash");
        builder.HasIndex(s => s.TokenFamilyId).HasDatabaseName("ix_sessions_token_family_id");
        builder.HasIndex(s => s.UserId).HasDatabaseName("ix_sessions_user_id");
        builder.Property(s => s.AccessExpiresAtUtc).HasColumnName("access_expires_at_utc").IsRequired();
        builder.Property(s => s.RefreshExpiresAtUtc).HasColumnName("refresh_expires_at_utc").IsRequired();
        builder.Property(s => s.SecurityVersionAtIssue).HasColumnName("security_version_at_issue").IsRequired();
        builder.Property(s => s.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(s => s.RevokedAtUtc).HasColumnName("revoked_at_utc");
    }
}

/// <summary>Fluent mapping for <c>refresh_tokens</c> (AUTH-03; DATA Â§3).</summary>
public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");
        builder.Property(t => t.SessionId).HasColumnName("session_id").IsRequired();
        builder.HasOne<UserSession>()
            .WithMany()
            .HasForeignKey(t => t.SessionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(t => t.TokenFamilyId).HasColumnName("token_family_id").IsRequired();
        builder.Property(t => t.TokenHash).HasColumnName("token_hash").IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("ux_refresh_tokens_token_hash");
        builder.HasIndex(t => t.TokenFamilyId).HasDatabaseName("ix_refresh_tokens_token_family_id");
        builder.Property(t => t.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(t => t.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
        builder.Property(t => t.ReplacedAtUtc).HasColumnName("replaced_at_utc");
        builder.Property(t => t.ReplacedById).HasColumnName("replaced_by_id");
        builder.HasOne<RefreshToken>()
            .WithMany()
            .HasForeignKey(t => t.ReplacedById)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(t => t.RevokedAtUtc).HasColumnName("revoked_at_utc");
    }
}

/// <summary>Fluent mapping for <c>devices</c> (AUTH-06; DATA Â§3).</summary>
public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("devices");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id");
        builder.Property(d => d.OwnerUserId).HasColumnName("owner_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(d => d.Label).HasColumnName("label").HasMaxLength(128);
        builder.Property(d => d.Status).HasColumnName("status").HasConversion<string>().IsRequired();
        builder.Property(d => d.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(d => d.ApprovedAtUtc).HasColumnName("approved_at_utc");
        builder.Property(d => d.RevokedAtUtc).HasColumnName("revoked_at_utc");
    }
}

/// <summary>Fluent mapping for <c>device_certificates</c> (AUTH-06; DATA Â§3).</summary>
public sealed class DeviceCertificateConfiguration : IEntityTypeConfiguration<DeviceCertificate>
{
    public void Configure(EntityTypeBuilder<DeviceCertificate> builder)
    {
        builder.ToTable("device_certificates");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.DeviceId).HasColumnName("device_id").IsRequired();
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(c => c.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(c => c.PublicFingerprint).HasColumnName("public_fingerprint").IsRequired();
        builder.HasIndex(c => c.PublicFingerprint).IsUnique().HasDatabaseName("ux_device_certificates_public_fingerprint");
        builder.Property(c => c.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
        builder.Property(c => c.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(c => c.RevokedAtUtc).HasColumnName("revoked_at_utc");
    }
}

/// <summary>Fluent mapping for <c>device_enrollments</c> (AUTH-06; DATA Â§3).</summary>
public sealed class DeviceEnrollmentConfiguration : IEntityTypeConfiguration<DeviceEnrollment>
{
    public void Configure(EntityTypeBuilder<DeviceEnrollment> builder)
    {
        builder.ToTable("device_enrollments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.DeviceId).HasColumnName("device_id").IsRequired();
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(e => e.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.RequestedByUserId).HasColumnName("requested_by_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.RequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.Status).HasColumnName("status").HasConversion<string>().IsRequired();
        builder.Property(e => e.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(e => e.ExpiresAtUtc).HasColumnName("expires_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>roles</c> (AUTH-04/05; DATA Â§3).</summary>
public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.Code).HasColumnName("code").IsRequired().HasMaxLength(64);
        builder.HasIndex(r => r.Code).IsUnique().HasDatabaseName("ux_roles_code");
        builder.Property(r => r.Name).HasColumnName("name").IsRequired().HasMaxLength(128);
    }
}

/// <summary>Fluent mapping for <c>permissions</c> (AUTH-05; DATA Â§3).</summary>
public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.Name).HasColumnName("name").IsRequired().HasMaxLength(128);
        builder.HasIndex(p => p.Name).IsUnique().HasDatabaseName("ux_permissions_name");
    }
}

/// <summary>Fluent mapping for <c>user_roles</c> (AUTH-04/05; DATA Â§3).</summary>
public sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.ToTable("user_roles");
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });
        builder.Property(ur => ur.UserId).HasColumnName("user_id");
        builder.Property(ur => ur.RoleId).HasColumnName("role_id");
        builder.HasOne(ur => ur.User)
            .WithMany()
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(ur => ur.Role)
            .WithMany()
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Fluent mapping for <c>role_permissions</c> (AUTH-05; DATA Â§3).</summary>
public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permissions");
        builder.HasKey(rp => new { rp.RoleId, rp.PermissionId });
        builder.Property(rp => rp.RoleId).HasColumnName("role_id");
        builder.Property(rp => rp.PermissionId).HasColumnName("permission_id");
        builder.HasOne(rp => rp.Role)
            .WithMany()
            .HasForeignKey(rp => rp.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(rp => rp.Permission)
            .WithMany()
            .HasForeignKey(rp => rp.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Fluent mapping for <c>resource_grants</c> (AUTH-05; DATA Â§3).</summary>
public sealed class ResourceGrantConfiguration : IEntityTypeConfiguration<ResourceGrant>
{
    public void Configure(EntityTypeBuilder<ResourceGrant> builder)
    {
        builder.ToTable("resource_grants");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("id");
        builder.Property(g => g.UserId).HasColumnName("user_id");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(g => g.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(g => g.RoleId).HasColumnName("role_id");
        builder.HasOne<Role>()
            .WithMany()
            .HasForeignKey(g => g.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(g => g.Dimension).HasColumnName("dimension").HasConversion<string>().IsRequired();
        builder.Property(g => g.ResourceId).HasColumnName("resource_id").IsRequired();
        builder.Property(g => g.PermissionName).HasColumnName("permission_name").IsRequired().HasMaxLength(128);
        builder.Property(g => g.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(g => g.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.HasIndex(g => new { g.UserId, g.Dimension, g.ResourceId, g.PermissionName })
            .IsUnique()
            .HasDatabaseName("ux_resource_grants_user_scope");
        builder.HasIndex(g => new { g.RoleId, g.Dimension, g.ResourceId, g.PermissionName })
            .IsUnique()
            .HasDatabaseName("ux_resource_grants_role_scope");
    }
}

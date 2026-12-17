using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Admin;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Features.Devices;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Infrastructure.Support;
using FriendPeanut.Infrastructure.Identity;
using FriendPeanut.Infrastructure.Persistence;
using FriendPeanut.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FriendPeanut.Infrastructure;

/// <summary>
/// Composition of Infrastructure services. The Api (composition root) calls
/// this with the deployment-supplied PostgreSQL connection string; no
/// connection string or secret is baked into this assembly.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddFriendPeanutInfrastructure(
        this IServiceCollection services,
        string postgresConnectionString)
    {
        if (string.IsNullOrWhiteSpace(postgresConnectionString))
        {
            throw new ArgumentException(
                "A PostgreSQL connection string must be supplied by deployment configuration.",
                nameof(postgresConnectionString));
        }

        services.AddDbContext<FriendPeanutDbContext>(options =>
            options.UseNpgsql(postgresConnectionString));

        services.AddScoped<IUserAccountStore, EfUserAccountStore>();
        services.AddScoped<IAuditRecorder, EfAuditRecorder>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ISessionStore, EfSessionStore>();
        services.AddScoped<IAuthorizationStore, EfAuthorizationStore>();
        services.AddScoped<IDeviceStore, EfDeviceStore>();
        services.AddScoped<IIdentityAdminStore, EfIdentityAdminStore>();

        services.AddScoped<ISessionIssuer, SessionIssuer>();
        services.AddScoped<AccessTokenValidator>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<LogoutHandlers>();
        services.AddScoped<BootstrapHandler>();
        services.AddScoped<ResourceAuthorizationService>();
        services.AddScoped<AdminUserService>();
        services.AddScoped<DeviceEnrollmentService>();
        services.AddScoped<ITelemetryStore, EfTelemetryStore>();
        services.AddScoped<IHeartbeatStore, EfHeartbeatStore>();
        services.AddScoped<ISupportReadStore, EfSupportReadStore>();
        services.AddScoped<IOperationsStore, EfOperationsStore>();
        services.AddScoped<IDiagnosticBundleStore, EfDiagnosticBundleStore>();
        services.AddScoped<IDatabaseReadinessCheck, DatabaseReadinessCheck>();
        services.AddScoped<IOutboxStore, EfOutboxStore>();
        services.AddScoped<OutboxDispatchService>();
        services.AddScoped<IImportStore, EfImportStore>();
        services.AddScoped<IBackupRecordStore, EfBackupRecordStore>();
        services.AddScoped<LegacyImportService>();
        services.AddScoped<BackupRecordService>();
        services.AddScoped<TelemetryService>();
        services.AddScoped<SupportQueryService>();
        services.AddScoped<OperationsService>();
        services.AddScoped<DiagnosticBundleService>();

        services.AddSingleton<ILegacySourceExtractor, FailClosedLegacyExtractor>();
        services.AddSingleton<IMfaStepUpValidator, FailClosedMfaStepUpValidator>();
        services.AddSingleton<IOperationsGateway, UnavailableOperationsGateway>();
        services.AddSingleton<IPasswordVerifier, PasswordHasherVerifier>();
        services.AddSingleton<ITokenGenerator, AuthTokenGenerator>();
        services.AddSingleton<IClock, SystemClock>();

        // AUTH-06/I-4 blocked: fail-closed until device enrollment exists.
        services.AddSingleton<IDeviceProofValidator, FailClosedDeviceProofValidator>();

        return services;
    }
}

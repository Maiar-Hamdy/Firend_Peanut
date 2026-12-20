using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Admin;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Features.Devices;
using FriendPeanut.Application.Features.Manufacturing;
using FriendPeanut.Application.Features.Manufacturing.Cracking;
using FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.ExternalProduction;
using FriendPeanut.Application.Features.Manufacturing.Peeling;
using FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.RecordSortingCost;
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

        // DbContext registration lives in AddInfrastructureServices so the
        // migration assembly is configured exactly once for the composition root.
        services.AddScoped<IUserAccountStore, FriendPeanut.Infrastructure.Repositories.UserAccountStore>();
        services.AddScoped<IAuthorizationStore, EfAuthorizationStore>();
        services.AddScoped<ISessionStore, FriendPeanut.Infrastructure.Repositories.SessionStore>();
        services.AddScoped<IDeviceStore, EfDeviceStore>();
        services.AddScoped<IIdentityAdminStore, EfIdentityAdminStore>();
        services.AddScoped<IAuditRecorder, EfAuditRecorder>();
        services.AddScoped<IOutboxStore, EfOutboxStore>();
        services.AddScoped<ISessionIssuer, SessionIssuer>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<AccessTokenValidator>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<LogoutHandlers>();
        services.AddScoped<BootstrapHandler>();
        services.AddScoped<ResourceAuthorizationService>();
        services.AddScoped<AdminUserService>();
        services.AddScoped<DeviceEnrollmentService>();
        services.AddScoped<IDatabaseReadinessCheck, DatabaseReadinessCheck>();
        services.AddScoped<ITelemetryStore, EfTelemetryStore>();
        services.AddScoped<IHeartbeatStore, EfHeartbeatStore>();
        services.AddScoped<ISupportReadStore, EfSupportReadStore>();
        services.AddScoped<IOperationsStore, EfOperationsStore>();
        services.AddScoped<IDiagnosticBundleStore, EfDiagnosticBundleStore>();
        services.AddScoped<IImportStore, EfImportStore>();
        services.AddScoped<IBackupRecordStore, EfBackupRecordStore>();
        services.AddScoped<OutboxDispatchService>();
        services.AddScoped<LegacyImportService>();
        services.AddScoped<BackupRecordService>();
        services.AddScoped<TelemetryService>();
        services.AddScoped<SupportQueryService>();
        services.AddScoped<OperationsService>();
        services.AddScoped<DiagnosticBundleService>();

        // Explicit manufacturing handlers not implementing ICommandHandler<,>
        services.AddScoped<ExecuteSortingOrderHandler>();
        services.AddScoped<PostSortingOrderHandler>();
        services.AddScoped<ReconcileSortingOrderHandler>();
        services.AddScoped<RecordSortingCostHandler>();
        services.AddScoped<IProductionStockPoster, ProductionStockPoster>();
        services.AddScoped<IRunPathGuard, RunPathGuard>();
        services.AddScoped<ExecutePeelingOrderHandler>();
        services.AddScoped<ExecuteCrackingOrderHandler>();
        services.AddScoped<ExecuteExternalProductionHandler>();

        services.AddSingleton<ILegacySourceExtractor, FailClosedLegacyExtractor>();
        services.AddSingleton<IMfaStepUpValidator, FailClosedMfaStepUpValidator>();
        services.AddSingleton<IOperationsGateway, UnavailableOperationsGateway>();
        services.AddSingleton<IPasswordVerifier, PasswordHasherVerifier>();
        services.AddSingleton<ITokenGenerator, AuthTokenGenerator>();
        services.AddSingleton<IClock, SystemClock>();

        // AUTH-06/I-4 blocked: fail-closed until device enrollment proof lands.
        services.AddSingleton<IDeviceProofValidator, FailClosedDeviceProofValidator>();

        return services;
    }
}

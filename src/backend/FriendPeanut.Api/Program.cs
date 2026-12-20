using FriendPeanut.Api.Auth;
using FriendPeanut.Api.BackgroundServices;
using FriendPeanut.Api.Hubs;
using FriendPeanut.Api.Middleware;
using FriendPeanut.Api.RateLimiting;
using FriendPeanut.Application;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Contracts.Platform;
using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Application.Features.Ai.Tools;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Features.Reports;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Ports;
using FriendPeanut.Infrastructure;
using FriendPeanut.Infrastructure.Ai;
using FriendPeanut.Infrastructure.Idempotency;
using FriendPeanut.Infrastructure.Persistence.Repositories;
using FriendPeanut.Infrastructure.Seed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

static T BindAndValidate<T>(IConfiguration configuration, string sectionName, Action<T> validate) where T : class, new()
{
    var options = new T();
    configuration.GetSection(sectionName).Bind(options);
    validate(options);
    return options;
}

// Business endpoints must fail at startup if a dependency is mis-wired.
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

var postgresConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(postgresConnectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection must be supplied by deployment configuration (e.g. ConnectionStrings__DefaultConnection environment variable or dotnet user-secrets).");
}

// Deployment-supplied operational policy. Startup fails instead of running
// with zero/insecure values if configuration is incomplete.
var authLoginOptions = BindAndValidate<AuthLoginOptions>(builder.Configuration, AuthLoginOptions.SectionName, o => o.Validate());
var authSessionOptions = BindAndValidate<AuthSessionOptions>(builder.Configuration, AuthSessionOptions.SectionName, o => o.Validate());
var authDeviceOptions = BindAndValidate<AuthDeviceOptions>(builder.Configuration, AuthDeviceOptions.SectionName, o => o.Validate());
var supportTelemetryOptions = BindAndValidate<SupportTelemetryOptions>(builder.Configuration, SupportTelemetryOptions.SectionName, o => o.Validate());
var outboxOptions = BindAndValidate<OutboxOptions>(builder.Configuration, OutboxOptions.SectionName, o => o.Validate());
builder.Services.AddSingleton(authLoginOptions);
builder.Services.AddSingleton(authSessionOptions);
builder.Services.AddSingleton(authDeviceOptions);
builder.Services.AddSingleton(supportTelemetryOptions);
builder.Services.AddSingleton(outboxOptions);

// Platform (identity/support/outbox) and business (finance/trade/master data) registrations.
builder.Services.AddFriendPeanutInfrastructure(postgresConnectionString);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddFinanceServices();
builder.Services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
builder.Services.AddScoped<IRealtimePublisher, SignalRRealtimePublisher>();
builder.Services.AddScoped<IExportJobRepository, ExportJobRepository>();
builder.Services.AddScoped<RequestExportHandler>();
builder.Services.AddScoped<IExportJobWorkStore, ExportJobWorkStore>();
builder.Services.AddScoped<IExportJobExecutionService, ExportJobExecutionService>();

// Friend AI: read-only tools are discovered so new tools cannot be forgotten.
foreach (var toolType in typeof(IAiReadTool).Assembly.GetTypes()
             .Where(t => t.IsClass && !t.IsAbstract && t.IsPublic && typeof(IAiReadTool).IsAssignableFrom(t)))
{
    builder.Services.AddScoped(typeof(IAiReadTool), toolType);
}
builder.Services.AddScoped<IAiReadStore, EfAiReadStore>();
builder.Services.AddScoped<IAiAuthorization, AiAuthorization>();
builder.Services.AddScoped<IAiToolDispatcher, AiToolDispatcher>();
builder.Services.AddScoped<IAiConversationRepository, EfAiConversationRepository>();
builder.Services.AddScoped<StartAiConversationHandler>();
builder.Services.AddScoped<GetConversationHandler>();
builder.Services.AddScoped<AddMessageToConversationHandler>();

// AUTH-01 IP-partitioned rate limiting (Backend Standards Â§12).
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext => LoginRateLimiterPolicy.GetPartition(httpContext, authLoginOptions));
});

builder.Services.AddSignalR();
builder.Services.AddHostedService<OutboxPublisherService>();
builder.Services.AddHostedService<ExportJobWorker>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllers().AddJsonOptions(opt =>
{
    opt.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Friend Peanut API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Opaque access token: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer"
    });
});

// Explicit CORS policy driven by deployment configuration (Backend Standards Â§12).
// Wildcard AllowAnyOrigin is strictly prohibited.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("ConfiguredOrigins", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
        else
        {
            policy.SetIsOriginAllowed(_ => false);
        }
    });
});

builder.Services.AddAuthentication().AddCookie();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization(options =>
{
    string[] additionalPolicies =
    [
        "reports.view",
        "stock.count.create",
        "agriculture.harvest.receive"
    ];
    foreach (var name in PermissionCatalog.All.Concat(additionalPolicies).Distinct())
    {
        options.AddPolicy(name, policy => policy
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(name)));
    }
});

builder.Services.AddCompleteBackendServices(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Friend Peanut API v1"));
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors("ConfiguredOrigins");
app.UseRateLimiter();
// Bearer tokens must be converted into ClaimsPrincipal before authorization runs.
app.UseMiddleware<AccessTokenAuthenticationMiddleware>();
app.UseAuthentication();
app.UseIdempotency();

app.UseAuthorization();
app.MapControllers();
app.MapHub<ChangesHub>("/hubs/v1/changes");

// Never auto-seed or auto-migrate on Production startup.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.SeedAsync();
}

app.Run();



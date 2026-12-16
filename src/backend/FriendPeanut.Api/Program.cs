using FriendPeanut.Api.Auth;
using FriendPeanut.Api.BackgroundServices;
using FriendPeanut.Api.Hubs;
using FriendPeanut.Api.ProblemDetails;
using FriendPeanut.Api.RateLimiting;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Admin;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Features.Devices;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// AUTH-01/03/06 security values are deployment-supplied configuration
// (OPEN I-1/O-2: no numeric lockout/rate/token values are specified, so none
// are defaulted — startup fails closed until they are supplied).
var loginOptions = builder.Configuration
    .GetSection(AuthLoginOptions.SectionName)
    .Get<AuthLoginOptions>() ?? new AuthLoginOptions();
loginOptions.Validate();
builder.Services.AddSingleton(loginOptions);

var sessionOptions = builder.Configuration
    .GetSection(AuthSessionOptions.SectionName)
    .Get<AuthSessionOptions>() ?? new AuthSessionOptions();
sessionOptions.Validate();
builder.Services.AddSingleton(sessionOptions);

var deviceOptions = builder.Configuration
    .GetSection(AuthDeviceOptions.SectionName)
    .Get<AuthDeviceOptions>() ?? new AuthDeviceOptions();
deviceOptions.Validate();
builder.Services.AddSingleton(deviceOptions);

var telemetryOptions = builder.Configuration
    .GetSection(SupportTelemetryOptions.SectionName)
    .Get<SupportTelemetryOptions>() ?? new SupportTelemetryOptions();
telemetryOptions.Validate();
builder.Services.AddSingleton(telemetryOptions);

var connectionString = builder.Configuration.GetConnectionString("PostgreSQL")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:PostgreSQL is required and must be supplied by deployment configuration.");

var outboxOptions = builder.Configuration
    .GetSection(OutboxOptions.SectionName)
    .Get<OutboxOptions>() ?? new OutboxOptions();
outboxOptions.Validate();
builder.Services.AddSingleton(outboxOptions);

builder.Services.AddFriendPeanutInfrastructure(connectionString);
builder.Services.AddScoped<LoginHandler>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<FriendPeanut.Application.Features.Support.IRealtimePublisher, SignalRRealtimePublisher>();
builder.Services.AddHostedService<OutboxPublisherService>();
builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // Partitioned by remote client IP (never by forwarded headers).
    options.AddPolicy("auth-login", httpContext => LoginRateLimiterPolicy.GetPartition(httpContext, loginOptions));
});

var app = builder.Build();

// Migrations are NEVER applied at API startup (DATA §8 step 4; CHARTER §4).
// Schema deployment is a deliberate, reviewed release operation.

app.UseSafeExceptionHandling();
app.UseMiddleware<AccessTokenAuthenticationMiddleware>();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHub<ChangesHub>("/hubs/v1/changes");

static IResult Problem(
    HttpContext httpContext,
    int statusCode,
    string title,
    string detail,
    string code,
    Dictionary<string, string[]>? errors = null)
{
    var extensions = new Dictionary<string, object?>
    {
        ["code"] = code,
        ["traceId"] = httpContext.TraceIdentifier,
    };
    if (errors is not null)
    {
        extensions["errors"] = errors;
    }

    return TypedResults.Problem(
        detail: detail,
        statusCode: statusCode,
        title: title,
        type: $"urn:friend-peanut:problem:{code.ToLowerInvariant().Replace('_', '-')}",
        extensions: extensions);
}

static IResult Unauthorized(HttpContext httpContext) =>
    Problem(httpContext, StatusCodes.Status401Unauthorized, "Authentication failed", "Authentication failed.", "AUTHENTICATION_FAILED");

static Guid? CallerUserId(HttpContext httpContext) =>
    Guid.TryParse(httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ? userId : null;

static object TokensPayload(IssuedTokens tokens) => new
{
    accessToken = tokens.AccessToken,
    refreshToken = tokens.RefreshToken,
    tokenType = "Bearer",
    expiresAtUtc = tokens.AccessExpiresAtUtc,
};

app.MapPost("/api/v1/auth/login", async Task<IResult> (
    [FromBody] LoginRequest? request,
    LoginHandler handler,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    if (request is null ||
        string.IsNullOrWhiteSpace(request.Login) ||
        request.Login.Trim().Length > AuthLoginLimits.MaxNormalizedLoginLength ||
        string.IsNullOrEmpty(request.Password))
    {
        var errors = new Dictionary<string, string[]>();
        if (request is null || string.IsNullOrWhiteSpace(request.Login))
        {
            errors["login"] = ["Login is required."];
        }
        else if (request.Login.Trim().Length > AuthLoginLimits.MaxNormalizedLoginLength)
        {
            // Mirrors users.normalized_login / audit_events.target varchar(256).
            errors["login"] = ["Login is too long."];
        }

        if (request is null || string.IsNullOrEmpty(request.Password))
        {
            errors["password"] = ["Password is required."];
        }

        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Login and password are required.", "VALIDATION_FAILED", errors);
    }

    var result = await handler.LoginAsync(request, httpContext.TraceIdentifier, cancellationToken);

    return (result.Outcome, result.Tokens) switch
    {
        // AUTH-02 MFA-enrolled accounts stop at MfaChallengeRequired (no tokens).
        (LoginOutcome.Succeeded, { } tokens) => TypedResults.Ok(TokensPayload(tokens)),
        // One generic failure for every rejection reason: unknown account,
        // bad password, disabled, locked out, bad device proof, and the
        // not-yet-implemented MFA step are indistinguishable to the caller.
        _ => Unauthorized(httpContext),
    };
}).RequireRateLimiting("auth-login");

app.MapPost("/api/v1/auth/refresh", async Task<IResult> (
    [FromBody] RefreshSessionHandler.Request? request,
    RefreshSessionHandler refreshHandler,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    if (request is null || string.IsNullOrWhiteSpace(request.RefreshToken))
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Refresh token is required.", "VALIDATION_FAILED",
            new Dictionary<string, string[]> { ["refreshToken"] = ["Refresh token is required."] });
    }

    var result = await refreshHandler.RefreshAsync(request, httpContext.TraceIdentifier, cancellationToken);
    return result.Tokens is { } tokens
        ? TypedResults.Ok(TokensPayload(tokens))
        : Unauthorized(httpContext);
});

app.MapPost("/api/v1/auth/logout", async Task<IResult> (
    LogoutHandlers logoutHandlers,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null ||
        !Guid.TryParse(httpContext.User.FindFirstValue(AccessTokenAuthenticationMiddleware.SessionIdClaim), out var sessionId))
    {
        return Unauthorized(httpContext);
    }

    await logoutHandlers.LogoutAsync(userId.Value, sessionId, httpContext.TraceIdentifier, cancellationToken);
    return TypedResults.NoContent();
});

app.MapPost("/api/v1/auth/logout-all", async Task<IResult> (
    LogoutHandlers logoutHandlers,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    await logoutHandlers.LogoutAllAsync(userId.Value, httpContext.TraceIdentifier, cancellationToken);
    return TypedResults.NoContent();
});

app.MapGet("/api/v1/me/bootstrap", async Task<IResult> (
    BootstrapHandler bootstrapHandler,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null ||
        !Guid.TryParse(httpContext.User.FindFirstValue(AccessTokenAuthenticationMiddleware.SessionIdClaim), out var sessionId))
    {
        return Unauthorized(httpContext);
    }

    var bootstrap = await bootstrapHandler.GetAsync(userId.Value, sessionId, httpContext.RequestAborted);
    return bootstrap is null ? Unauthorized(httpContext) : TypedResults.Ok(bootstrap);
});

app.MapPost("/api/v1/device-enrollments", async Task<IResult> (
    [FromBody] DeviceEnrollmentRequest? request,
    DeviceEnrollmentService enrollmentService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null || string.IsNullOrWhiteSpace(request.PublicFingerprint))
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Device fingerprint is required.", "VALIDATION_FAILED",
            new Dictionary<string, string[]> { ["publicFingerprint"] = ["Device fingerprint is required."] });
    }

    var deviceId = await enrollmentService.RequestEnrollmentAsync(
        userId.Value,
        request.PublicFingerprint,
        request.CertificateExpiresAtUtc,
        request.Label,
        httpContext.TraceIdentifier,
        cancellationToken);
    return TypedResults.Ok(new { deviceId });
});

app.MapPost("/api/v1/support/devices/{id:guid}/approve", async Task<IResult> (
    Guid id,
    DeviceEnrollmentService enrollmentService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await enrollmentService.ApproveAsync(userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return DeviceOutcomeResult(httpContext, outcome);
});

app.MapPost("/api/v1/support/devices/{id:guid}/revoke", async Task<IResult> (
    Guid id,
    DeviceEnrollmentService enrollmentService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await enrollmentService.RevokeAsync(userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return DeviceOutcomeResult(httpContext, outcome);
});

app.MapPost("/api/v1/admin/users", async Task<IResult> (
    [FromBody] AdminUserService.CreateUserCommand? request,
    AdminUserService adminService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "User data is required.", "VALIDATION_FAILED");
    }

    var (outcome, createdId) = await adminService.CreateUserAsync(
        userId.Value, request, httpContext.TraceIdentifier, cancellationToken);
    return outcome switch
    {
        AdminOutcome.Done => TypedResults.Ok(new { userId = createdId }),
        AdminOutcome.Forbidden => Problem(httpContext, StatusCodes.Status403Forbidden, "Forbidden", "The caller is not allowed to perform this action.", "FORBIDDEN"),
        AdminOutcome.Conflict => Problem(httpContext, StatusCodes.Status409Conflict, "Conflict", "An account with this login already exists.", "CONFLICT"),
        _ => Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Invalid user data.", "VALIDATION_FAILED"),
    };
});

app.MapPatch("/api/v1/admin/users/{id:guid}", async Task<IResult> (
    Guid id,
    [FromBody] UpdateUserRequest? request,
    AdminUserService adminService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Update data is required.", "VALIDATION_FAILED");
    }

    AdminOutcome outcome;
    if (request.IsActive is { } isActive)
    {
        outcome = await adminService.SetActiveAsync(userId.Value, id, isActive, httpContext.TraceIdentifier, cancellationToken);
        if (outcome != AdminOutcome.Done)
        {
            return AdminProblem(httpContext, outcome);
        }
    }

    if (request.AccessProfile is { } profile)
    {
        outcome = await adminService.SetProfileAsync(userId.Value, id, profile, httpContext.TraceIdentifier, cancellationToken);
        if (outcome != AdminOutcome.Done)
        {
            return AdminProblem(httpContext, outcome);
        }
    }

    if (request.RemoteEligible is { } remoteEligible)
    {
        outcome = await adminService.SetRemoteEligibleAsync(userId.Value, id, remoteEligible, httpContext.TraceIdentifier, cancellationToken);
        if (outcome != AdminOutcome.Done)
        {
            return AdminProblem(httpContext, outcome);
        }
    }

    return TypedResults.NoContent();
});

app.MapPost("/api/v1/admin/grants", async Task<IResult> (
    [FromBody] GrantRequest? request,
    AdminUserService adminService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null ||
        !Enum.TryParse<ResourceDimension>(request.Dimension, ignoreCase: true, out var dimension))
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "A valid grant dimension is required.", "VALIDATION_FAILED");
    }

    var outcome = await adminService.AddGrantAsync(
        userId.Value, request.UserId, request.RoleId, dimension, request.ResourceId,
        request.PermissionName, httpContext.TraceIdentifier, cancellationToken);
    return outcome == AdminOutcome.Done
        ? TypedResults.NoContent()
        : AdminProblem(httpContext, outcome);
});

app.MapDelete("/api/v1/admin/grants/{id:guid}", async Task<IResult> (
    Guid id,
    AdminUserService adminService,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await adminService.RemoveGrantAsync(userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return outcome == AdminOutcome.Done
        ? TypedResults.NoContent()
        : AdminProblem(httpContext, outcome);
});

// ---- Support stage (SUP-01..12 control plane; execution adapters blocked) ----

static IResult SupportProblem(HttpContext httpContext, SupportOutcome outcome) => outcome switch
{
    SupportOutcome.Forbidden => Problem(httpContext, StatusCodes.Status403Forbidden, "Forbidden", "The caller is not allowed to perform this action.", "FORBIDDEN"),
    SupportOutcome.NotFound => Problem(httpContext, StatusCodes.Status404NotFound, "Not found", "Resource not found.", "NOT_FOUND"),
    SupportOutcome.StepUpRequired => Problem(httpContext, StatusCodes.Status403Forbidden, "Step-up required", "Recent MFA step-up is required for this operation.", "STEP_UP_REQUIRED"),
    SupportOutcome.Conflict => Problem(httpContext, StatusCodes.Status409Conflict, "Conflict", "The request conflicts with current state.", "CONFLICT"),
    SupportOutcome.NotActionable => Problem(httpContext, StatusCodes.Status409Conflict, "Conflict", "The resource is not in an actionable state.", "NOT_ACTIONABLE"),
    SupportOutcome.GatewayUnavailable => Problem(httpContext, StatusCodes.Status503ServiceUnavailable, "Unavailable", "Operations adapter is unavailable.", "OPERATIONS_ADAPTER_UNAVAILABLE"),
    _ => Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Invalid request.", "VALIDATION_FAILED"),
};

app.MapGet("/api/v1/support/overview", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, overview) = await queries.GetOverviewAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(overview) : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/devices", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, devices) = await queries.GetDevicesAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(devices) : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/devices/{id:guid}", async Task<IResult> (
    Guid id,
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, device) = await queries.GetDeviceAsync(userId.Value, id, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(device) : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/devices/heartbeats", async Task<IResult> (
    [FromBody] HeartbeatRequest? request,
    TelemetryService telemetry,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Heartbeat data is required.", "VALIDATION_FAILED");
    }

    var outcome = await telemetry.RecordHeartbeatAsync(
        userId.Value, request.DeviceId, request.AppVersion, request.AgentVersion,
        request.ClientObservedAtUtc, httpContext.TraceIdentifier, cancellationToken);
    return outcome == TelemetryOutcome.Done
        ? TypedResults.NoContent()
        : SupportProblem(httpContext, outcome switch
        {
            TelemetryOutcome.Forbidden => SupportOutcome.Forbidden,
            TelemetryOutcome.NotFound => SupportOutcome.NotFound,
            _ => SupportOutcome.ValidationFailed,
        });
});

app.MapPost("/api/v1/telemetry/batches", async Task<IResult> (
    [FromBody] TelemetryBatchRequest? request,
    TelemetryService telemetry,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request?.Events is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Telemetry events are required.", "VALIDATION_FAILED");
    }

    var result = await telemetry.IngestAsync(
        userId.Value, request.DeviceId, request.Events, httpContext.TraceIdentifier, cancellationToken);
    return result.Outcome == TelemetryOutcome.Done
        ? TypedResults.Ok(new
        {
            accepted = result.Accepted,
            duplicates = result.Duplicates,
            highestContiguousSequence = result.HighestContiguousSequence,
            missingSequences = result.MissingSequences,
        })
        : SupportProblem(httpContext, result.Outcome switch
        {
            TelemetryOutcome.Forbidden => SupportOutcome.Forbidden,
            TelemetryOutcome.NotFound => SupportOutcome.NotFound,
            _ => SupportOutcome.ValidationFailed,
        });
});

app.MapGet("/api/v1/support/logs", async Task<IResult> (
    Guid? deviceId,
    Guid? sessionId,
    string? level,
    string? traceId,
    string? component,
    DateTimeOffset? fromUtc,
    DateTimeOffset? toUtc,
    string? cursor,
    int? pageSize,
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var decoded = SupportQueryService.DecodeCursor(cursor);
    if (cursor is not null && decoded is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Cursor is invalid.", "VALIDATION_FAILED");
    }

    var filter = new LogQueryFilter(
        deviceId, sessionId, level, traceId, component, fromUtc, toUtc,
        decoded?.Ticks ?? 0, decoded?.Id);
    var (outcome, result) = await queries.QueryLogsAsync(
        userId.Value, filter, pageSize ?? 25, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { events = result!.Events, nextCursor = result.NextCursor })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/diagnostic-bundles", async Task<IResult> (
    [FromBody] DiagnosticBundleService.BundleCommand? request,
    DiagnosticBundleService bundles,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Bundle filter is required.", "VALIDATION_FAILED");
    }

    var (outcome, bundle) = await bundles.CreateAsync(
        userId.Value, request, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { bundleId = bundle!.Id, eventCount = bundle.EventCount, content = bundle.Content })
        : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/network/targets", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, assets) = await queries.GetNetworkTargetsAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(assets) : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/network/targets/{id:guid}/capabilities", async Task<IResult> (
    Guid id,
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, capabilities) = await queries.GetCapabilitiesAsync(userId.Value, id, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(capabilities) : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/vpn/devices", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, state) = await queries.GetVpnStateAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { supported = state!.Supported, provider = state.Provider, reason = state.Reason, devices = Array.Empty<object>() })
        : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/vpn/policy", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, state) = await queries.GetVpnStateAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { supported = state!.Supported, provider = state.Provider, reason = state.Reason })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/network/change-previews", async Task<IResult> (
    [FromBody] OperationsService.PreviewCommand? request,
    OperationsService operations,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Preview data is required.", "VALIDATION_FAILED");
    }

    var (outcome, plan) = await operations.CreatePreviewAsync(
        userId.Value, request, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { planId = plan!.Id, planHash = plan.PlanHash })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/operations", async Task<IResult> (
    [FromBody] OperationsService.CreateOperationCommand? request,
    OperationsService operations,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null ||
        !Guid.TryParse(httpContext.User.FindFirstValue(AccessTokenAuthenticationMiddleware.SessionIdClaim), out var sessionId))
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Operation data is required.", "VALIDATION_FAILED");
    }

    var (outcome, job) = await operations.CreateOperationAsync(
        userId.Value, sessionId, request, httpContext.TraceIdentifier, cancellationToken);
    return outcome switch
    {
        SupportOutcome.Done => TypedResults.Accepted($"/api/v1/support/operations/{job!.Id}", new { jobId = job.Id, state = job.State.ToString() }),
        SupportOutcome.GatewayUnavailable => TypedResults.Accepted($"/api/v1/support/operations/{job!.Id}", new { jobId = job.Id, state = job.State.ToString(), errorCode = job.ErrorCode }),
        _ => SupportProblem(httpContext, outcome),
    };
});

app.MapGet("/api/v1/support/operations/{id:guid}", async Task<IResult> (
    Guid id,
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, detail) = await queries.GetOperationAsync(userId.Value, id, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { job = detail!.Value.Job, steps = detail.Value.Steps })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/operations/{id:guid}/cancel", async Task<IResult> (
    Guid id,
    OperationsService operations,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await operations.CancelAsync(userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/operations/{id:guid}/confirm", async Task<IResult> (
    Guid id,
    [FromBody] ConfirmRequest? request,
    OperationsService operations,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await operations.ConfirmAsync(
        userId.Value, id, request?.Nonce, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/backups", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, runs) = await queries.GetBackupRunsAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(runs) : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/support/restore-drills", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, drills) = await queries.GetRestoreDrillsAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(drills) : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/updates/plans", async Task<IResult> (
    [FromBody] ReleasePlanRequest? request,
    OperationsService operations,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Release plan data is required.", "VALIDATION_FAILED");
    }

    var (outcome, job) = await operations.CreateReleasePlanAsync(
        userId.Value, request.Version, request.ManifestJson, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Accepted($"/api/v1/support/operations/{job!.Id}", new { jobId = job.Id, state = job.State })
        : SupportProblem(httpContext, outcome);
});

// ---- Operations stage (OPS-01..08 control plane; execution boundaries blocked) ----

app.MapGet("/health/live", () => TypedResults.Ok(new { status = "live" }));

app.MapGet("/health/ready", async Task<IResult> (HttpContext httpContext, CancellationToken cancellationToken) =>
{
    var readiness = httpContext.RequestServices.GetRequiredService<FriendPeanut.Application.Ports.Identity.IDatabaseReadinessCheck>();
    var ready = await readiness.CanConnectAsync(cancellationToken);
    return ready
        ? TypedResults.Ok(new { status = "ready" })
        : Problem(httpContext, StatusCodes.Status503ServiceUnavailable, "Not ready", "Database is not reachable.", "NOT_READY");
});

app.MapGet("/api/v1/support/capacity", async Task<IResult> (
    SupportQueryService queries,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, snapshot) = await queries.GetCapacityAsync(userId.Value, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.Ok(snapshot) : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/backups", async Task<IResult> (
    [FromBody] BackupRecordService.BackupRunCommand? request,
    BackupRecordService backups,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Backup record data is required.", "VALIDATION_FAILED");
    }

    var outcome = await backups.RecordBackupRunAsync(userId.Value, request, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/support/restore-drills", async Task<IResult> (
    [FromBody] BackupRecordService.RestoreDrillCommand? request,
    BackupRecordService backups,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Restore drill data is required.", "VALIDATION_FAILED");
    }

    var outcome = await backups.RecordRestoreDrillAsync(userId.Value, request, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/admin/import/batches", async Task<IResult> (
    [FromBody] CreateImportBatchRequest? request,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Batch data is required.", "VALIDATION_FAILED");
    }

    var (outcome, batch) = await imports.CreateBatchAsync(
        userId.Value, request.SourceName, request.SourceFingerprint, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { batchId = batch!.Id, status = batch.Status.ToString() })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/admin/import/batches/{id:guid}/rows", async Task<IResult> (
    Guid id,
    [FromBody] StageRowsRequest? request,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request?.Rows is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Rows are required.", "VALIDATION_FAILED");
    }

    var result = await imports.StageRowsAsync(
        userId.Value, id, request.Rows, httpContext.TraceIdentifier, cancellationToken);
    return result.Outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { accepted = result.Accepted, duplicates = result.Duplicates, rejected = result.Rejected })
        : SupportProblem(httpContext, result.Outcome);
});

app.MapPost("/api/v1/admin/import/batches/{id:guid}/validate", async Task<IResult> (
    Guid id,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, valid, invalid) = await imports.ValidateAsync(
        userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { valid, invalid })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/admin/import/batches/{id:guid}/reconcile", async Task<IResult> (
    Guid id,
    [FromBody] ReconcileRequest? request,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request?.ExpectedTotals is null)
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Expected totals are required.", "VALIDATION_FAILED");
    }

    var (outcome, report) = await imports.ReconcileAsync(
        userId.Value, id, request.ExpectedTotals, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new { reportId = report!.Id, discrepancyCount = report.DiscrepancyCount, report = report.ReportJson })
        : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/admin/import/batches/{id:guid}/accept", async Task<IResult> (
    Guid id,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await imports.AcceptAsync(userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/admin/import/batches/{id:guid}/cutover-ready", async Task<IResult> (
    Guid id,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var outcome = await imports.MarkCutoverReadyAsync(userId.Value, id, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapPost("/api/v1/admin/import/batches/{id:guid}/extract", async Task<IResult> (
    Guid id,
    [FromBody] ExtractRequest? request,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    if (request is null || string.IsNullOrWhiteSpace(request.SourcePath))
    {
        return Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Source path is required.", "VALIDATION_FAILED");
    }

    var outcome = await imports.ExtractIntoBatchAsync(
        userId.Value, id, request.SourcePath, httpContext.TraceIdentifier, cancellationToken);
    return outcome == SupportOutcome.Done ? TypedResults.NoContent() : SupportProblem(httpContext, outcome);
});

app.MapGet("/api/v1/admin/import/batches/{id:guid}", async Task<IResult> (
    Guid id,
    LegacyImportService imports,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var userId = CallerUserId(httpContext);
    if (userId is null)
    {
        return Unauthorized(httpContext);
    }

    var (outcome, view) = await imports.GetBatchAsync(userId.Value, id, cancellationToken);
    return outcome == SupportOutcome.Done
        ? TypedResults.Ok(new
        {
            batchId = view!.Batch.Id,
            status = view.Batch.Status.ToString(),
            totalRows = view.TotalRows,
            validRows = view.ValidRows,
            invalidRows = view.InvalidRows,
            latestDiscrepancyCount = view.LatestReport?.DiscrepancyCount,
        })
        : SupportProblem(httpContext, outcome);
});

static IResult DeviceOutcomeResult(HttpContext httpContext, DeviceOutcome outcome) => outcome switch
{
    DeviceOutcome.Done => TypedResults.NoContent(),
    DeviceOutcome.Forbidden => Problem(httpContext, StatusCodes.Status403Forbidden, "Forbidden", "The caller is not allowed to perform this action.", "FORBIDDEN"),
    DeviceOutcome.NotFound => Problem(httpContext, StatusCodes.Status404NotFound, "Not found", "Device not found.", "NOT_FOUND"),
    _ => Problem(httpContext, StatusCodes.Status409Conflict, "Conflict", "Device enrollment is not actionable.", "DEVICE_ENROLLMENT_NOT_ACTIONABLE"),
};

static IResult AdminProblem(HttpContext httpContext, AdminOutcome outcome) => outcome switch
{
    AdminOutcome.Forbidden => Problem(httpContext, StatusCodes.Status403Forbidden, "Forbidden", "The caller is not allowed to perform this action.", "FORBIDDEN"),
    AdminOutcome.NotFound => Problem(httpContext, StatusCodes.Status404NotFound, "Not found", "User not found.", "NOT_FOUND"),
    AdminOutcome.Conflict => Problem(httpContext, StatusCodes.Status409Conflict, "Conflict", "An account with this login already exists.", "CONFLICT"),
    AdminOutcome.LastOwnerProtected => Problem(httpContext, StatusCodes.Status409Conflict, "Conflict", "The last active BusinessAdmin cannot be removed or deactivated.", "LAST_OWNER_PROTECTED"),
    _ => Problem(httpContext, StatusCodes.Status400BadRequest, "Validation failed", "Invalid request.", "VALIDATION_FAILED"),
};

app.Run();

// Enables WebApplicationFactory<Program> in integration tests.
public partial class Program
{
}

public sealed record DeviceEnrollmentRequest(string PublicFingerprint, DateTimeOffset CertificateExpiresAtUtc, string? Label);

public sealed record UpdateUserRequest(bool? IsActive, AccessProfile? AccessProfile, bool? RemoteEligible);

public sealed record GrantRequest(Guid? UserId, Guid? RoleId, string Dimension, Guid ResourceId, string PermissionName);

public sealed record HeartbeatRequest(Guid DeviceId, string? AppVersion, string? AgentVersion, DateTimeOffset ClientObservedAtUtc);

public sealed record TelemetryBatchRequest(Guid DeviceId, IReadOnlyList<TelemetryEventInput> Events);

public sealed record ConfirmRequest(string? Nonce);

public sealed record ReleasePlanRequest(string Version, string ManifestJson);

public sealed record CreateImportBatchRequest(string SourceName, string SourceFingerprint);

public sealed record StageRowsRequest(IReadOnlyList<ImportStageRowInput> Rows);

public sealed record ReconcileRequest(IReadOnlyDictionary<string, string> ExpectedTotals);

public sealed record ExtractRequest(string SourcePath);

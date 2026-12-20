using System.Net;
using System.Text.Json;
using FriendPeanut.Application.Common.Transactions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Api.Middleware;

/// <summary>
/// Centralized safe exception handler translating domain, validation,
/// concurrency, authorization, and unexpected failures into RFC 7807 / RFC 9457
/// Problem Details responses without leaking internal stack traces or SQL
/// (Backend Standards §14).
/// </summary>
public sealed class GlobalExceptionHandlerMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionHandlerMiddleware> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {Method} {Path} was canceled by the client.",
                context.Request.Method, context.Request.Path);
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value)
                ? value?.ToString() ?? context.TraceIdentifier
                : context.TraceIdentifier;

            var (status, code, type, title, detail) = MapException(ex);

            if (status >= 500)
            {
                logger.LogError(ex,
                    "Unhandled exception on {Method} {Path} (CorrelationId={CorrelationId})",
                    context.Request.Method, context.Request.Path, correlationId);
            }
            else
            {
                logger.LogWarning(ex,
                    "Handled request error {Code} ({Status}) on {Method} {Path} (CorrelationId={CorrelationId})",
                    code, status, context.Request.Method, context.Request.Path, correlationId);
            }

            if (context.Response.HasStarted)
                return;

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";

            var problemDetails = new
            {
                type,
                title,
                status,
                detail,
                code,
                traceId = context.TraceIdentifier,
                correlationId
            };

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(problemDetails, JsonOptions),
                context.RequestAborted);
        }
    }

    private static (int Status, string Code, string Type, string Title, string Detail) MapException(Exception ex)
    {
        return ex switch
        {
            FriendPeanut.Domain.Common.Exceptions.PolicyPendingException pending => (
                StatusCodes.Status422UnprocessableEntity,
                "POLICY_PENDING",
                "urn:friendpeanut:problem:policy-pending",
                "Policy Pending",
                pending.Message),

            FriendPeanut.Domain.Exceptions.NotFoundException notFound => (
                StatusCodes.Status404NotFound,
                "NOT_FOUND",
                "urn:friendpeanut:problem:not-found",
                "Resource Not Found",
                notFound.Message),

            FriendPeanut.Domain.Exceptions.ConcurrencyException or ConcurrencyConflictException => (
                StatusCodes.Status409Conflict,
                "CONCURRENCY_CONFLICT",
                "urn:friendpeanut:problem:concurrency-conflict",
                "Concurrency Conflict",
                "The resource was modified by another request. Please refresh and retry."),

            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "FORBIDDEN",
                "urn:friendpeanut:problem:forbidden",
                "Forbidden",
                "You do not have permission to perform this action."),

            FriendPeanut.Domain.Common.Exceptions.BusinessRuleViolationException rule => (
                StatusCodes.Status409Conflict,
                "BUSINESS_RULE_VIOLATION",
                "urn:friendpeanut:problem:business-rule-violation",
                "Business Rule Violation",
                rule.Message),

            FriendPeanut.Domain.Common.Exceptions.DomainException d1 => (
                StatusCodes.Status400BadRequest,
                "DOMAIN_VALIDATION_ERROR",
                "urn:friendpeanut:problem:domain-validation",
                "Validation Error",
                d1.Message),

            FriendPeanut.Domain.Exceptions.DomainException d2 => (
                StatusCodes.Status400BadRequest,
                "DOMAIN_VALIDATION_ERROR",
                "urn:friendpeanut:problem:domain-validation",
                "Validation Error",
                d2.Message),

            FriendPeanut.Domain.Shared.DomainException d3 => (
                StatusCodes.Status400BadRequest,
                "DOMAIN_VALIDATION_ERROR",
                "urn:friendpeanut:problem:domain-validation",
                "Validation Error",
                d3.Message),

            ArgumentException arg => (
                StatusCodes.Status400BadRequest,
                "INVALID_ARGUMENT",
                "urn:friendpeanut:problem:invalid-argument",
                "Invalid Request",
                arg.Message),

            _ => (
                (int)HttpStatusCode.InternalServerError,
                "INTERNAL_ERROR",
                "urn:friendpeanut:problem:internal-error",
                "Internal Server Error",
                "An unexpected error occurred.")
        };
    }
}

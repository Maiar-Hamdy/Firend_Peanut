using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.ProblemDetails;

/// <summary>
/// Centralized safe error handling (D5): every unhandled exception becomes a
/// generic RFC 9457 Problem Details response. Exception messages, stack
/// traces, SQL, and other internals are never exposed to callers. Expected
/// business outcomes (400 validation, 401 generic auth failure, 429 rate
/// limiting) are produced before this handler and are unaffected.
/// </summary>
public static class ApiExceptionHandlerExtensions
{
    public static IApplicationBuilder UseSafeExceptionHandling(this IApplicationBuilder app) =>
        app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
        {
            var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal server error",
                Detail = "An unexpected error occurred.",
                Type = "urn:friendpeanut:problem:internal-error",
            };
            problem.Extensions["code"] = "INTERNAL_ERROR";
            problem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(problem, context.RequestAborted);
        }));
}

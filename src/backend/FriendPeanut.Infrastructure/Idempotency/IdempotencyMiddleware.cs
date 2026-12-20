using System.Threading.Tasks;
using FriendPeanut.Application.Contracts.Platform;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Infrastructure.Idempotency;

public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IdempotencyMiddleware> _logger;
    public IdempotencyMiddleware(RequestDelegate next, ILogger<IdempotencyMiddleware> logger) { _next = next; _logger = logger; }

    public async Task InvokeAsync(HttpContext context, IIdempotencyStore store)
    {
        if (context.Request.Method == "POST" || context.Request.Method == "PUT")
        {
            var key = context.Request.Headers["Idempotency-Key"].ToString();
            if (!string.IsNullOrEmpty(key) && await store.ExistsAsync(key, context.RequestAborted))
            {
                _logger.LogInformation("Idempotent request replayed: {Key}", key);
                var cached = await store.GetResultAsync(key, context.RequestAborted);
                context.Response.ContentType = "application/json";
                context.Response.StatusCode = 200;
                await context.Response.WriteAsync(cached ?? "{}", context.RequestAborted);
                return;
            }
        }
        await _next(context);
    }
}

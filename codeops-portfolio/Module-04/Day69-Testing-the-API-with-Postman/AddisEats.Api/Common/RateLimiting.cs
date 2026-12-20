using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Common;

public static class RateLimiting
{
    public static IServiceCollection AddAddisEatsRateLimits(this IServiceCollection services, IConfiguration config)
    {
        var authPerMinute = config.GetValue("RateLimits:AuthPerMinute", 5);
        var ordersPerMinute = config.GetValue("RateLimits:OrdersPerMinute", 10);

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Login and register: counted per address, because the caller has no token yet.
            o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(Ip(ctx), _ => Window(authPerMinute)));

            // Orders: counted per user when a token is present, so one shared mobile address cannot lock out a neighbourhood.
            o.AddPolicy("orders", ctx => RateLimitPartition.GetFixedWindowLimiter(Subject(ctx), _ => Window(ordersPerMinute)));

            o.OnRejected = async (context, ct) =>
            {
                var http = context.HttpContext;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(wait.TotalSeconds)).ToString();

                await http.Response.WriteAsJsonAsync(new
                {
                    type = "https://addiseats.et/errors/rate-limited",
                    title = "Too many requests.",
                    status = 429,
                    detail = "Wait and try again. The Retry-After header says how many seconds.",
                    code = "RATE_LIMITED",
                    traceId = http.TraceIdentifier
                }, ct);
            };
        });
        return services;
    }

    private static FixedWindowRateLimiterOptions Window(int permits) =>
        new() { PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 };

    private static string Ip(HttpContext ctx) => "ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown");

    private static string Subject(HttpContext ctx) =>
        ctx.User.FindFirst("sub")?.Value is { } sub ? "user:" + sub : Ip(ctx);
}
namespace AddisEats.Api.Middleware;

public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext ctx)
    {
        // Swagger UI (development only) needs scripts and styles, so the strict policy skips its pages.
        var isSwagger = ctx.Request.Path.StartsWithSegments("/swagger");

        // OnStarting runs just before the headers are sent, so it also covers short-circuited and error responses.
        ctx.Response.OnStarting(() =>
        {
            var h = ctx.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "no-referrer";
            if (!isSwagger)
            {
                h["X-Frame-Options"] = "DENY";
                h["Content-Security-Policy"] = "default-src 'none'";
            }
            h.Remove("Server");
            return Task.CompletedTask;
        });

        return next(ctx);
    }
}
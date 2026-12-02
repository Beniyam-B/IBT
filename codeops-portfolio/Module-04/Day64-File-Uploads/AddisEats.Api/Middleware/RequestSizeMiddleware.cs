using AddisEats.Api.Common;

namespace AddisEats.Api.Middleware;

// Turns "body too large" into a clean 413 instead of reading it all, or an unhandled exception.
public class RequestSizeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        if (ctx.Request.ContentLength > RequestLimits.MaxBodyBytes) { await TooLarge(ctx); return; }

        try { await next(ctx); }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge && !ctx.Response.HasStarted)
        {
            await TooLarge(ctx);   // a chunked body that grew past the limit
        }
    }

    private static async Task TooLarge(HttpContext ctx)
    {
        ctx.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        await ctx.Response.WriteAsJsonAsync(new
        {
            type = "https://addiseats.et/errors/payload-too-large",
            title = "The request body is too large.",
            status = 413,
            detail = $"The body may be at most {RequestLimits.MaxBodyBytes / 1024 / 1024} MB.",
            code = "PAYLOAD_TOO_LARGE",
            traceId = ctx.TraceIdentifier
        });
    }
}
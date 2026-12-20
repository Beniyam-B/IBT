using AddisEats.Api.Common;

namespace AddisEats.Api.Middleware;

// Turns "body too large" into a clean 413 instead of reading it all, or an unhandled exception.
public class RequestSizeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        if (ctx.Request.ContentLength > LimitFor(ctx.Request)) { await TooLarge(ctx); return; }

        try { await next(ctx); }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge && !ctx.Response.HasStarted)
        {
            await TooLarge(ctx);   // a chunked body that grew past its limit
        }
    }

    // The two photo routes raise their own limit with [RequestSizeLimit]; this pre-check must agree with it.
    private static long LimitFor(HttpRequest r)
    {
        var path = r.Path.Value ?? "";
        var isPhoto = HttpMethods.IsPost(r.Method) &&
            (path.EndsWith("/photo", StringComparison.OrdinalIgnoreCase) || path.EndsWith("/confirmation-photo", StringComparison.OrdinalIgnoreCase));
        return isPhoto ? RequestLimits.MaxUploadBodyBytes : RequestLimits.MaxBodyBytes;
    }

    private static async Task TooLarge(HttpContext ctx)
    {
        ctx.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        await ctx.Response.WriteAsJsonAsync(new
        {
            type = "https://addiseats.et/errors/payload-too-large",
            title = "The request body is too large.",
            status = 413,
            detail = "The request body is over the size limit for this endpoint.",
            code = "PAYLOAD_TOO_LARGE",
            traceId = ctx.TraceIdentifier
        });
    }
}
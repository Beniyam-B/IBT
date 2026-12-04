using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Common.Filters;

// Errors the framework writes itself (a wrong content type) arrive as a plain ProblemDetails. This gives them the
// same shape as every other error: a catalogue code and the request's correlation id.
public class ProblemShapeFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext ctx)
    {
        if (ctx.Result is not ObjectResult { Value: ProblemDetails problem } || problem.Extensions.ContainsKey("code"))
        {
            return;   // not an error body, or one of ours already
        }

        if (problem.Status != StatusCodes.Status415UnsupportedMediaType)
        {
            return;
        }

        var error = ErrorCatalogue.UnsupportedMediaType;

        problem.Type = $"https://addiseats.et/errors/{error.Code.ToLowerInvariant().Replace('_', '-')}";
        problem.Title = error.Title;
        problem.Detail = "Send the body as application/json and set the Content-Type header to match.";
        problem.Instance = ctx.HttpContext.Request.Path.Value ?? "";
        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
    }

    public void OnResultExecuted(ResultExecutedContext ctx)
    {
    }
}

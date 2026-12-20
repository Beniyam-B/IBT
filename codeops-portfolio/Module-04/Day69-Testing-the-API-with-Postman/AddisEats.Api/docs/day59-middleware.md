# Day 59 notes: middleware and the request pipeline

> A record of Day 59. The current design is in the main README.

## Exercise 5: a scoped service in a middleware constructor

Convention middleware is created **once**, when the pipeline is built, and the same instance then serves every request. A scoped service is meant to live for one request. Put it in the constructor and the first instance is captured and shared by every customer, forever.

**In Development** the framework refuses it, because scope validation is on there:

```
dotnet : Unhandled exception. System.InvalidOperationException: Cannot resolve scoped service
```

**With validation off** (the Staging environment, and Production) it starts and works for the first request. Two requests sent at the same moment to `/lab/alpha` and `/lab/beta`, twice:

```
round 1 : ids = 1101c7af5f40404b84b29802293ece9a, 1101c7af5f40404b84b29802293ece9a | paths = /beta, /beta
round 2 : ids = 1101c7af5f40404b84b29802293ece9a, 1101c7af5f40404b84b29802293ece9a | paths = /alpha, /alpha
```

The same id every time (one object for everyone), and both requests report the same path: one of them is shown the other customer's data. On a real API that is one customer seeing another's order.

**The fix** is to take the scoped service as a parameter of `InvokeAsync`, which the framework resolves per request. The same experiment:

```
round 1 : ids = 0c7b09d8d8a146a5980f736d1d5a1fd4, e49f1d7ac8494d8bbda9cd28690b3c50 | paths = /beta, /alpha
round 2 : ids = e48ffa88c7464bc2b5d9e92def4d8c2a, 175d2249ae194270b28a6870308ff9b9 | paths = /beta, /alpha
```

Different ids, and each request sees its own path. The rule: the constructor is for things that live as long as the app (`RequestDelegate`, `ILogger`, `IOptions`). Anything scoped arrives through `InvokeAsync`. The lab route exists only in Development.

## Exercise 6: UseAuthorization above UseAuthentication (a scratch branch, since deleted)

Authentication works out who the caller is and authorization decides what they may do, so authentication has to come first. I protected `GET /api/v1/secure` with `[Authorize]` and a demo login (a caller counts as logged in when it sends `X-Demo-User`), then ran the pipeline both ways.

### Correct order (`UseAuthentication`, then `UseAuthorization`)

```
HTTP/1.1 401 Unauthorized
Content-Length: 0
Date: Mon, 23 Nov 2026 07:22:45 GMT
Server: Kestrel
X-Correlation-Id: 9d4eb88bd21c4f60aca1f9bdf38839c8

HTTP/1.1 200 OK
Content-Type: application/json; charset=utf-8
Date: Mon, 23 Nov 2026 07:22:45 GMT
Server: Kestrel
Transfer-Encoding: chunked
X-Correlation-Id: d8658aaa1e874a86ab6a8006991fd519

{"message":"You are in.","user":"almaz"}

--- log

10:22:46 warn: Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware[3] => SpanId:4188535474f70a11, TraceId:b6377ca647569b0f966d4078acf16cf8, ParentId:0000000000000000 => ConnectionId:0HNQ96A965P66 => RequestPath:/api/v1/secure RequestId:0HNQ96A965P66:00000001 => CorrelationId:9d4eb88bd21c4f60aca1f9bdf38839c8 Failed to determine the https port for redirect.
10:22:46 info: Microsoft.AspNetCore.Authorization.DefaultAuthorizationService[2] => SpanId:4188535474f70a11, TraceId:b6377ca647569b0f966d4078acf16cf8, ParentId:0000000000000000 => ConnectionId:0HNQ96A965P66 => RequestPath:/api/v1/secure RequestId:0HNQ96A965P66:00000001 => CorrelationId:9d4eb88bd21c4f60aca1f9bdf38839c8 Authorization failed. These requirements were not met: DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
10:22:46 info: AddisEats.Api.Auth.DemoHeaderAuthHandler[12] => SpanId:4188535474f70a11, TraceId:b6377ca647569b0f966d4078acf16cf8, ParentId:0000000000000000 => ConnectionId:0HNQ96A965P66 => RequestPath:/api/v1/secure RequestId:0HNQ96A965P66:00000001 => CorrelationId:9d4eb88bd21c4f60aca1f9bdf38839c8 AuthenticationScheme: DemoHeader was challenged.
10:22:46 info: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:4188535474f70a11, TraceId:b6377ca647569b0f966d4078acf16cf8, ParentId:0000000000000000 => ConnectionId:0HNQ96A965P66 => RequestPath:/api/v1/secure RequestId:0HNQ96A965P66:00000001 => CorrelationId:9d4eb88bd21c4f60aca1f9bdf38839c8 GET /api/v1/secure -> 401 in 119ms
10:22:46 info: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:214b56636c9952f3, TraceId:98185ab8fea6992202a9029b7b1f93ab, ParentId:0000000000000000 => ConnectionId:0HNQ96A965P67 => RequestPath:/api/v1/secure RequestId:0HNQ96A965P67:00000001 => CorrelationId:d8658aaa1e874a86ab6a8006991fd519 GET /api/v1/secure -> 200 in 65ms
```

### Reordered (`UseAuthorization`, then `UseAuthentication`)

```
HTTP/1.1 401 Unauthorized
Content-Length: 0
Date: Mon, 23 Nov 2026 07:23:34 GMT
Server: Kestrel
X-Correlation-Id: 400132ef4d754faa9a3173e178b1a4b9

HTTP/1.1 401 Unauthorized
Content-Length: 0
Date: Mon, 23 Nov 2026 07:23:34 GMT
Server: Kestrel
X-Correlation-Id: 9cbfd7140cca447c8d7905e87b76e2c5


--- log

10:23:35 warn: Microsoft.AspNetCore.HttpsPolicy.HttpsRedirectionMiddleware[3] => SpanId:bb2971e050abddae, TraceId:774c59ad2741b1f2693ddd4ae9a59862, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MP => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MP:00000001 => CorrelationId:400132ef4d754faa9a3173e178b1a4b9 Failed to determine the https port for redirect.
10:23:35 info: Microsoft.AspNetCore.Authorization.DefaultAuthorizationService[2] => SpanId:bb2971e050abddae, TraceId:774c59ad2741b1f2693ddd4ae9a59862, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MP => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MP:00000001 => CorrelationId:400132ef4d754faa9a3173e178b1a4b9 Authorization failed. These requirements were not met: DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
10:23:35 info: AddisEats.Api.Auth.DemoHeaderAuthHandler[12] => SpanId:bb2971e050abddae, TraceId:774c59ad2741b1f2693ddd4ae9a59862, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MP => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MP:00000001 => CorrelationId:400132ef4d754faa9a3173e178b1a4b9 AuthenticationScheme: DemoHeader was challenged.
10:23:35 info: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:bb2971e050abddae, TraceId:774c59ad2741b1f2693ddd4ae9a59862, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MP => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MP:00000001 => CorrelationId:400132ef4d754faa9a3173e178b1a4b9 GET /api/v1/secure -> 401 in 110ms
10:23:35 info: Microsoft.AspNetCore.Authorization.DefaultAuthorizationService[2] => SpanId:50e2486cdda99b95, TraceId:fb6783eb70c35c784e15f6dca0fa0d76, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MQ => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MQ:00000001 => CorrelationId:9cbfd7140cca447c8d7905e87b76e2c5 Authorization failed. These requirements were not met: DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
10:23:35 info: AddisEats.Api.Auth.DemoHeaderAuthHandler[12] => SpanId:50e2486cdda99b95, TraceId:fb6783eb70c35c784e15f6dca0fa0d76, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MQ => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MQ:00000001 => CorrelationId:9cbfd7140cca447c8d7905e87b76e2c5 AuthenticationScheme: DemoHeader was challenged.
10:23:35 info: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:50e2486cdda99b95, TraceId:fb6783eb70c35c784e15f6dca0fa0d76, ParentId:0000000000000000 => ConnectionId:0HNQ96ANRB6MQ => RequestPath:/api/v1/secure RequestId:0HNQ96ANRB6MQ:00000001 => CorrelationId:9cbfd7140cca447c8d7905e87b76e2c5 GET /api/v1/secure -> 401 in 22ms
```

In the reordered pipeline authorization asks "may this user proceed?" before anything has identified the user, so it sees an anonymous caller and refuses. A caller with perfectly valid credentials is rejected, and the log says the request failed authorization, not that the credentials were wrong. This is the bug to remember: if every protected route returns 401 for a valid login, check the order of these two lines first.

## Exercise 7: the audit action filter

> Superseded on Day 60: this filter logged bound arguments with the phone redacted. It now logs only ids and flags and never a request body (see the logging policy in the README).

`AuditActionFilter` logs the name of the action that ran and its bound arguments, with phone numbers and other secrets replaced by `***`. It is registered after the unknown-parameter filter, so a request that filter rejects never reaches an action and is never audited. A real entry from the log (`POST /api/v1/orders`):

```
10:27:00 info: AddisEats.Api.Filters.AuditActionFilter[0] => SpanId:026a2aea2f06c084, TraceId:9d3369ba01df9a29b7b71c90d2e5ddb5, ParentId:0000000000000000 => ConnectionId:0HNQ96CKO9N2J => RequestPath:/api/v1/orders RequestId:0HNQ96CKO9N2J:00000001 => CorrelationId:audit-post => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Action AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) with {"request":{"restaurantId":1,"menuItemId":1,"quantity":2,"phone":"***","isScheduled":false,"scheduledFor":null}}
```

**Why this could not be middleware:** middleware runs before routing has chosen an action and before model binding, so all it can see is the raw request stream, not the action name or the bound, validated arguments.

## Exercise 8: the pipeline, line by line

This is the pipeline half of `Program.cs`, copied from the code. A request travels down it, and the response travels back up. The order is dependency order, not alphabetical: each step needs something the previous one established.

```csharp
var app = builder.Build();

// ---- 2. The pipeline, top to bottom. The order is the design.
app.UseMiddleware<ExceptionHandlingMiddleware>();   // outermost: it can report a failure in anything below it
app.UseMiddleware<CorrelationIdMiddleware>();       // the id exists before anything logs
app.UseMiddleware<RequestTimingMiddleware>();       // measures everything below it, so it comes early

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Development only: a deliberate throw, to prove the handler works. Hidden from Swagger.
    app.MapGet("/api/v1/debug/throw", IResult () => throw new InvalidOperationException("deliberate failure for testing"))
       .ExcludeFromDescription();

    // Development only: a slow route, to see the Warning from the timing middleware.
    app.MapGet("/api/v1/debug/slow", async (int? ms) =>
    {
        var wait = Math.Clamp(ms ?? 1500, 0, 5000);
        await Task.Delay(wait);
        return Results.Ok(new { waitedMs = wait });
    }).ExcludeFromDescription();
}

app.UseHttpsRedirection();
app.UseCors(FrontendPolicy);   // before routing, so a preflight request is answered

// A branch: only requests whose path starts with /admin enter it. Everything else carries on down the main pipeline.
app.Map("/admin", admin =>
{
    admin.UseMiddleware<ApiKeyMiddleware>();   // runs first inside the branch and stops the request if the key is wrong

    // The terminal step of the branch. If the key middleware short-circuits, this line never appears in the log.
    admin.Run(async ctx =>
    {
        var log = ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Admin");
        log.LogInformation("admin handler ran");

        await ctx.Response.WriteAsJsonAsync(new
        {
            restaurants = AddisEats.Api.Data.SeedData.Restaurants.Count,
            menuItems = AddisEats.Api.Data.SeedData.MenuItems.Count,
            orders = AddisEats.Api.Data.SeedData.Orders.Count
        });
    });
});
// Lab (exercise 5), never in Production: shows how a scoped service behaves inside middleware.
if (app.Environment.IsDevelopment())
{
    app.Map("/lab", lab =>
    {
        lab.UseMiddleware<RequestScratchMiddleware>();
        lab.Run(ctx => ctx.Response.WriteAsync("lab ok"));
    });
}

app.UseRouting();              // decides which endpoint matches, without running it
// app.UseRateLimiter();       // Day 63: after routing, so limits can differ per endpoint
// app.UseAuthentication();    // Day 61: who is the caller
// app.UseAuthorization();     // Day 62: may they proceed
app.MapControllers();          // runs the endpoint: terminal, nothing after it ever executes

app.Run();




```

Why each line sits where it does:

| # | Step | Why it is here |
|---|------|----------------|
| 1 | `ExceptionHandlingMiddleware` | Outermost, so it wraps everything below it and is the only component that can report a failure in any of the others. If it were later, a crash in an earlier step would escape as a raw 500. |
| 2 | `CorrelationIdMiddleware` | Before anything logs, so every later log line and every error body carries the id. Just inside the exception handler: the trace id is already on the request by the time an exception travels back up, and the header is added with `OnStarting` so it survives the handler clearing the response. |
| 3 | `RequestTimingMiddleware` | Early, so it measures the whole pipeline below it and not only the controller. After the correlation id, so the timing line already carries it. Reversed, it would not. |
| 4 | `UseSwagger`, `UseSwaggerUI` (Development) | Middleware that answers `/swagger` itself and short-circuits, so those requests never reach MVC. Development only. |
| 5 | `/api/v1/debug/*` routes (Development) | A deliberate throw and a slow route, to prove the exception handler and the Warning threshold work. Never exposed outside Development. |
| 6 | `UseHttpsRedirection` | Decided before anything reads the request in detail. |
| 7 | `UseCors` | Before routing, so a browser preflight (OPTIONS) request is answered without needing an endpoint. |
| 8 | `Map("/admin")` with `ApiKeyMiddleware` | A branch: only `/admin` requests enter it, so the key check never touches the public API. It sits after HTTPS and CORS so they still apply, and before routing because admin requests never need MVC. A wrong key short-circuits with 401 and nothing after it runs. |
| 9 | `/lab` branch (Development) | The scoped-lifetime experiment (exercise 5), correct version. Development only. |
| 10 | `UseRouting` | Selects the endpoint but does not run it. The gap between this and `MapControllers` is where rate limiting, authentication and authorization live. |
| 11 | `// UseRateLimiter` (Day 63) | After routing, so limits can differ per endpoint, and before authentication so a flood is refused cheaply. |
| 12 | `// UseAuthentication` (Day 61) | Establishes who the caller is. Must precede authorization: reversed, authorization sees an anonymous user and rejects valid credentials (exercise 6). |
| 13 | `// UseAuthorization` (Day 62) | Decides whether that caller may proceed. Needs the endpoint (from routing) and the identity (from authentication). |
| 14 | `MapControllers` | Terminal: runs the endpoint, and nothing registered after it ever executes. The action filters (unknown parameters, then audit) run inside it. |
| 15 | `Run` | Starts listening. |

**Static files** (step 3 in the usual canonical order) are not used, because this is an API with no files to serve. If they were added, `UseStaticFiles` would go after HTTPS redirection and before CORS, since a file needs no routing.


## Day 59 summary

New this week:
- `CorrelationIdMiddleware`: accepts a safe `X-Correlation-Id` or generates one, stores it as the request's trace id, returns it on every response (including errors) and attaches it to every log line.
- `RequestTimingMiddleware`: logs method, path, status and milliseconds, at Warning above 1000 ms.
- `ApiKeyMiddleware`: short-circuits with 401 on an `/admin` branch. The key comes from configuration (the `Admin__ApiKey` environment variable) and is never committed.
- `AuditActionFilter`: logs the action and its arguments, with phone numbers redacted.
- A fully ordered pipeline with `UseRouting` explicit and `UseRateLimiter`, `UseAuthentication` and `UseAuthorization` present but commented, ready for Days 61 to 63.

Rules this week enforced:
- No scoped service is ever injected into a middleware constructor. Scoped services arrive through `InvokeAsync`.
- The exception middleware is registered before everything else.
- Authentication comes before authorization.

## Capstone verification (from a real run)

Run on 2026-11-23 19:12 against the running API, with the admin key set in the environment. Every check passed:

```
PASS  error response carries the id (body and header): 404 not found
PASS  error response carries the id (body and header): 400 validation
PASS  error response carries the id (body and header): 400 unknown parameter
PASS  error response carries the id (body and header): 401 admin key
PASS  error response carries the id (body and header): 500 deliberate throw
PASS  admin: no key and a wrong key are 401, the right key is 200
PASS  admin: the handler ran for the right key only (exactly once)
PASS  admin: the refused requests never reached the handler
PASS  the correlation id is inside the timing log line
PASS  a slow request is logged as warn
PASS  audit: the order is audited with the phone redacted
PASS  audit: the phone number is nowhere in the log
PASS  audit: a rejected request is never audited
PASS  no scoped service in any middleware constructor
PASS  the exception middleware is registered before everything else
PASS  the pipeline matches the canonical order, including the commented future lines
```

Log lines from the same run. The correlation id is inside the timing line, the slow request is a warning, and the audit entry has the phone redacted:

```
19:06:51 info: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:2763e61438ae3fe1, TraceId:969a8dfd800f5246bf999b9399e21375, ParentId:0000000000000000 => ConnectionId:0HNQ9FF4G9PPS => RequestPath:/api/v1/restaurants/9999 RequestId:0HNQ9FF4G9PPS:00000001 => CorrelationId:cap-404 GET /api/v1/restaurants/9999 -> 404 in 31ms

19:06:55 warn: AddisEats.Api.Middleware.RequestTimingMiddleware[0] => SpanId:bbf0f5d9600c8e1e, TraceId:76dd75abd0966ae6744d5add8093259d, ParentId:0000000000000000 => ConnectionId:0HNQ9FF4G9PQ4 => RequestPath:/api/v1/debug/slow RequestId:0HNQ9FF4G9PQ4:00000001 => CorrelationId:cap-slow GET /api/v1/debug/slow -> 200 in 1548ms

19:06:56 info: AddisEats.Api.Filters.AuditActionFilter[0] => SpanId:be211d957224ebbb, TraceId:7b6f625994fa9d853649d3b81aabdb6f, ParentId:0000000000000000 => ConnectionId:0HNQ9FF4G9PQ5 => RequestPath:/api/v1/orders RequestId:0HNQ9FF4G9PQ5:00000001 => CorrelationId:cap-audit => AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) Action AddisEats.Api.Controllers.OrdersController.Create (AddisEats.Api) with {"request":{"restaurantId":1,"menuItemId":1,"quantity":2,"phone":"***","isScheduled":false,"scheduledFor":null}}
```




using System.Reflection;
using AddisEats.Api.Auth;
using AddisEats.Api.Storage;
using AddisEats.Api.Notifications;
using AddisEats.Api.Hubs;
using AddisEats.Api.Ai;
using AddisEats.Api.Jobs;
using Microsoft.OpenApi;
using System.Text.Json;
using System.Text.Json.Serialization;
using AddisEats.Api.Common;
using AddisEats.Api.Common.Filters;
using AddisEats.Api.Middleware;
using AddisEats.Api.Configuration;
using AddisEats.Api.Services;
using AddisEats.Api.Services.MenuServices;
using AddisEats.Api.Services.OrderServices;
using AddisEats.Api.Services.RestaurantServices;

const string FrontendPolicy = "frontend";

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(o => { o.AddServerHeader = false; o.Limits.MaxRequestBodySize = RequestLimits.MaxBodyBytes; });   // do not advertise the server

// ---- 1. Register services: what the app CAN do
builder.Services.AddControllers(options =>
    {
        options.Filters.Add<RejectUnknownQueryParametersFilter>();   // first: a rejected request never reaches the audit
        options.Filters.Add<AuditActionFilter>();
        options.Filters.Add<ProblemShapeFilter>();   // framework-written errors get our code and trace id
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Binding and parsing failures use the same error shape as every other failure.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value is { Errors.Count: > 0 })
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(e => entry.Key.StartsWith("$")
                            ? "This field is not accepted, or its value has the wrong type."
                            : !string.IsNullOrWhiteSpace(e.ErrorMessage)
                            ? e.ErrorMessage
                            : e.Exception is JsonException
                                ? "The request body is malformed, has a value of the wrong type, or has a field this endpoint does not accept."
                                : "The value is invalid.")
                        .ToArray());

            return ProblemFactory.Create(
                ErrorCatalogue.ValidationFailed,
                "One or more fields are missing or malformed.",
                context.HttpContext,
                errors);
        };
    })
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        o.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        o.JsonSerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;   // a field we do not know is a 400
    });

builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Addis Eats API",
        Version = "v1",
        Description = """
            Ordering and delivery for restaurants in Addis Ababa.

            **Errors.** Every error body is an RFC 7807 `ProblemDetails` with a machine-readable `code` and a `traceId`. Switch on `code`, never on the message.

            **Correlation.** Send an `X-Correlation-Id` header to follow one request through the logs. It comes back on every response.

            **Money.** Every amount is in Ethiopian birr (ETB), a decimal with at most two places.

            **Authentication.** Bearer JWT. Log in at `POST /api/v1/auth/login`, then send `Authorization: Bearer <accessToken>`.
            """
    });
    // Where the API listens. Postman and other tools read this, so an imported collection works without editing.
    o.AddServer(new OpenApiServer { Url = "http://localhost:5217", Description = "Local development" });
    // The XML comments in the code become the descriptions on the Swagger page.
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    o.IncludeXmlComments(xml);
    o.UseInlineDefinitionsForEnums();
});

builder.Services.Configure<MenuOptions>(builder.Configuration.GetSection(MenuOptions.SectionName));
builder.Services.Configure<OrderOptions>(builder.Configuration.GetSection(OrderOptions.SectionName));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IRequestScratch, RequestScratch>();

// CORS: origins come from configuration (Cors:Origins), never from code.
var allowedOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendPolicy, policy =>
        policy.WithOrigins(allowedOrigins)
              .WithMethods("GET", "POST", "PATCH", "DELETE")
              .WithHeaders("Authorization", "Content-Type", "X-Correlation-Id", "X-SignalR-User-Agent", "X-Requested-With")
              .AllowCredentials()));

builder.Services.AddAddisEatsAuth(builder.Configuration);
builder.Services.AddAddisEatsRateLimits(builder.Configuration);
builder.Services.AddAddisEatsUploads();
builder.Services.AddAddisEatsRealtime();   // before notifications: the live push is the fast path and runs first
builder.Services.AddAddisEatsNotifications(builder.Configuration);
builder.Services.AddAddisEatsAi(builder.Configuration);
builder.Services.AddAddisEatsJobs(builder.Configuration);
builder.Services.AddAddisEatsAuthorization();

var app = builder.Build();

// ---- 2. The pipeline, top to bottom. The order is the design.
app.UseMiddleware<SecurityHeadersMiddleware>();   // first: every response, even an error, carries the headers
app.UseMiddleware<ExceptionHandlingMiddleware>();   // outermost: it can report a failure in anything below it
app.UseMiddleware<CorrelationIdMiddleware>();       // the id exists before anything logs
app.UseMiddleware<RequestTimingMiddleware>();       // measures everything below it, so it comes early
app.UseMiddleware<RequestSizeMiddleware>();       // 413 for a body over the cap

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Development only: a deliberate throw, to prove the handler works. Hidden from Swagger.
    app.MapGet("/api/v1/debug/throw", IResult () => throw new InvalidOperationException("deliberate failure for testing"))
       .ExcludeFromDescription().AllowAnonymous();

    // Development only: a slow route, to see the Warning from the timing middleware.
    app.MapGet("/api/v1/debug/slow", async (int? ms, CancellationToken ct) =>
    {
        var wait = Math.Clamp(ms ?? 1500, 0, 5000);
        await Task.Delay(wait, ct);
        return Results.Ok(new { waitedMs = wait });
    }).ExcludeFromDescription().AllowAnonymous();
}

if (!app.Environment.IsDevelopment()) app.UseHsts();   // production only: it would pin localhost to https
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
app.UseAuthentication();      // Day 61: who is the caller
app.UseRateLimiter();         // Day 63: after authentication, so limits can be per user
app.UseAuthorization();       // Day 62: may they proceed
app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders");   // a second front door, beside the controllers

app.Run();













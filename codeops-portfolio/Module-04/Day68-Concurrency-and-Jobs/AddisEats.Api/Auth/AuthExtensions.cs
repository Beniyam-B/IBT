using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace AddisEats.Api.Auth;

public static class AuthExtensions
{
    public static IServiceCollection AddAddisEatsAuth(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(config.GetSection(JwtOptions.SectionName));
        var jwt = config.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.SigningKey.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey is missing or shorter than 32 characters. Set it with 'dotnet user-secrets set Jwt:SigningKey <value>' (development) or the Jwt__SigningKey environment variable (production).");

        services.AddSingleton<UserStore>();
        services.AddSingleton<TokenService>();
        services.AddAuthorization();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.MapInboundClaims = false;   // keep "sub" and "role" as written
                o.Events = new JwtBearerEvents
                {
                    // A browser WebSocket cannot send an Authorization header, so the hub token travels in the query string.
                    OnMessageReceived = ctx =>
                    {
                        var token = ctx.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            ctx.Token = token;   // only here: a URL is logged by proxies and servers, so a token in it is a working credential
                        return Task.CompletedTask;
                    }
                };
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,            ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,          ValidAudience = jwt.Audience,
                    ValidateLifetime = true,          ClockSkew = TimeSpan.FromSeconds(30),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });
        return services;
    }
}
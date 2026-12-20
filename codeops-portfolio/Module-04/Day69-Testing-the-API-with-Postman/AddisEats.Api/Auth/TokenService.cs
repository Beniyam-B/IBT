using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AddisEats.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace AddisEats.Api.Auth;

public class TokenService(IOptions<JwtOptions> options)
{
    private readonly JwtOptions _o = options.Value;

    public string CreateAccessToken(User user)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new("role", user.Role)
        };
        if (user.Role == Roles.Restaurant && user.Verified) claims.Add(new Claim("verified", "true"));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_o.SigningKey));
        var now = DateTime.UtcNow;
        var token = new JwtSecurityToken(_o.Issuer, _o.Audience, claims, now, now.AddMinutes(_o.AccessMinutes),
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public RefreshToken CreateRefreshToken(int userId) => new()
    {
        Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
        UserId = userId,
        ExpiresUtc = DateTime.UtcNow.AddDays(_o.RefreshDays)
    };
}
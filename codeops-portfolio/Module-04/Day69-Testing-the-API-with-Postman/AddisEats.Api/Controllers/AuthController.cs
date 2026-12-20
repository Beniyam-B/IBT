using Microsoft.AspNetCore.RateLimiting;
using AddisEats.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AppUser = AddisEats.Api.Models.User;

namespace AddisEats.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/auth")]
[Tags("Auth")]
public class AuthController(UserStore users, TokenService tokens) : ControllerBase
{
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ProblemDetails), 429)]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserDto), 201)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public IActionResult Register(RegisterDto dto)
    {
        var u = users.Register(dto.FullName, dto.Phone, dto.Password);
        if (u is null) return Problem(statusCode: 409, title: "That phone number is already registered.");
        return StatusCode(201, new UserDto(u.Id, u.FullName, u.Role));
    }

    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ProblemDetails), 429)]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    public IActionResult Login(LoginDto dto)
    {
        var u = users.FindByPhone(dto.Phone);
        if (u is null || !users.CheckPassword(u, dto.Password)) return Invalid();
        return Ok(Issue(u));
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 401)]
    public IActionResult Refresh(RefreshDto dto)
    {
        var old = users.FindToken(dto.RefreshToken);
        if (old is null) return Invalid();
        if (old.RevokedUtc is not null) { users.RevokeAll(old.UserId); return Invalid(); }   // reuse = theft: kill the chain
        var u = users.FindById(old.UserId);
        if (!old.IsActive || u is null) return Invalid();

        var next = tokens.CreateRefreshToken(u.Id);
        old.RevokedUtc = DateTime.UtcNow;
        old.ReplacedBy = next.Token;
        users.Save(next);
        return Ok(new AuthResponse(tokens.CreateAccessToken(u), next.Token));
    }

    [HttpPost("logout")]
    [ProducesResponseType(204)]
    public IActionResult Logout(RefreshDto dto)
    {
        var t = users.FindToken(dto.RefreshToken);
        if (t is not null && t.RevokedUtc is null) t.RevokedUtc = DateTime.UtcNow;
        return NoContent();
    }

    private AuthResponse Issue(AppUser u)
    {
        var rt = tokens.CreateRefreshToken(u.Id);
        users.Save(rt);
        return new(tokens.CreateAccessToken(u), rt.Token);
    }

    private ObjectResult Invalid() => Problem(statusCode: 401, title: "Invalid credentials or token.");
}
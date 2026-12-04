using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Auth;

public class RegisterDto
{
    [Required, StringLength(80)] public string FullName { get; set; } = "";
    [Required, EthiopianMobile] public string Phone { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8)] public string Password { get; set; } = "";
}

public class LoginDto
{
    [Required] public string Phone { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class RefreshDto
{
    [Required] public string RefreshToken { get; set; } = "";
}

public record AuthResponse(string AccessToken, string RefreshToken);
public record UserDto(int Id, string FullName, string Role);
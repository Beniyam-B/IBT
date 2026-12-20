namespace AddisEats.Api.Models;

public class User
{
    public int Id { get; init; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";   // seed data uses example.com addresses only
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Customer;
    public int? RestaurantId { get; set; }
    public bool Verified { get; set; }
}
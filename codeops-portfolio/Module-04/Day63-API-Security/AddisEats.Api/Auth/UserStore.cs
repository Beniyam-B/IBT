using AddisEats.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace AddisEats.Api.Auth;

// In-memory users and refresh tokens (no database yet).
public class UserStore
{
    private readonly object _gate = new();
    private readonly List<User> _users = new();
    private readonly List<RefreshToken> _tokens = new();
    private readonly PasswordHasher<User> _hasher = new();
    private int _nextId = 1;

    public UserStore()
    {
        const string pw = "Passw0rd!";   // dev seed only
        Add("Almaz Bekele",   "0911000001", pw, Roles.Customer);
        Add("Dawit Haile",    "0911000002", pw, Roles.Customer);
        Add("Yod Owner",      "0911100001", pw, Roles.Restaurant, 1, true);
        Add("Lucy Owner",     "0911100003", pw, Roles.Restaurant, 3, false);
        Add("Kebede Courier", "0911200001", pw, Roles.Courier);
    }

    public User? FindById(int id) { lock (_gate) return _users.FirstOrDefault(u => u.Id == id); }
    public User? FindByPhone(string phone) { lock (_gate) return _users.FirstOrDefault(u => u.Phone == phone); }

    public User? Register(string fullName, string phone, string password)
    {
        lock (_gate) return _users.Any(u => u.Phone == phone) ? null : Add(fullName, phone, password, Roles.Customer);
    }

    public bool CheckPassword(User user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    public void Save(RefreshToken t) { lock (_gate) _tokens.Add(t); }
    public RefreshToken? FindToken(string token) { lock (_gate) return _tokens.FirstOrDefault(t => t.Token == token); }

    public void RevokeAll(int userId)
    {
        lock (_gate)
            foreach (var t in _tokens.Where(t => t.UserId == userId && t.RevokedUtc is null))
                t.RevokedUtc = DateTime.UtcNow;
    }

    private User Add(string name, string phone, string password, string role, int? restaurantId = null, bool verified = false)
    {
        var u = new User { Id = _nextId++, FullName = name, Phone = phone, Role = role, RestaurantId = restaurantId, Verified = verified };
        u.PasswordHash = _hasher.HashPassword(u, password);
        _users.Add(u);
        return u;
    }
}
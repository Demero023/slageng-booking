using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using backend.Models;

namespace backend.Services;

public class AuthService
{
    private readonly SupabaseClient _db;
    private readonly IConfiguration _config;

    public AuthService(SupabaseClient db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        // 1. Find staff by username (via Supabase)
        var staff = await _db.GetAsync<Staff>(
            $"rest/v1/staff?username=eq.{Uri.EscapeDataString(request.Username)}&select=*", ct);

        if (staff.Count == 0) return null;

        var user = staff[0];

        // 2. Verify password against the hash
        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return null;

        // 3. Generate JWT
        var token = GenerateJwt(user);

        return new LoginResponse
        {
            Token = token,
            Username = user.Username,
            Role = user.Role
        };
    }

    private string GenerateJwt(Staff user)
    {
        var jwt = _config.GetSection("Jwt");
        var secret = jwt["Secret"] ?? throw new InvalidOperationException("JWT Secret not configured.");
        var issuer = jwt["Issuer"] ?? "slageng-api";
        var audience = jwt["Audience"] ?? "slageng-admin";
        var hours = int.TryParse(jwt["ExpiryHours"], out var h) ? h : 8;

        var key = new SymmetricSecurityKey(Convert.FromBase64String(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(hours),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
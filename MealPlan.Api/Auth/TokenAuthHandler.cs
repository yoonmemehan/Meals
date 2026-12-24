using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace MealPlan.Api.Auth;

public sealed class TokenService(IConfiguration config)
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(
        config["Jwt:Secret"] ?? "SmartCompanyCanteen_DevSecretKey_ChangeInProd_2026!");

    public string CreateToken(int userId, string email, string role, string fullName)
    {
        var payload = new TokenPayload(userId, email, role, fullName, DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds());
        var json = JsonSerializer.SerializeToUtf8Bytes(payload);
        var data = Convert.ToBase64String(json);
        var sig = ComputeHmac(data);
        return $"{data}.{sig}";
    }

    public TokenPayload? ValidateToken(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 2) return null;

        var expectedSig = ComputeHmac(parts[0]);
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(parts[1]),
                Encoding.UTF8.GetBytes(expectedSig)))
            return null;

        var json = Convert.FromBase64String(parts[0]);
        var payload = JsonSerializer.Deserialize<TokenPayload>(json);
        if (payload is null || payload.Exp < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return null;

        return payload;
    }

    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    private string ComputeHmac(string data)
    {
        using var hmac = new HMACSHA256(_key);
        return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }
}

public sealed record TokenPayload(int UserId, string Email, string Role, string FullName, long Exp);

public sealed class TokenAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    TokenService tokenService)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Bearer";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        var token = header["Bearer ".Length..].Trim();
        var payload = tokenService.ValidateToken(token);
        if (payload is null)
            return Task.FromResult(AuthenticateResult.Fail("Invalid or expired token."));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, payload.UserId.ToString()),
            new Claim(ClaimTypes.Email, payload.Email),
            new Claim(ClaimTypes.Role, payload.Role),
            new Claim(ClaimTypes.Name, payload.FullName)
        };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

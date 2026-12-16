using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetRandevuSistemi.Data;
using VetRandevuSistemi.Models.Entities;

namespace VetRandevuSistemi.Mcp;

/// <summary>
/// MCP istemcilerinin (MCP Inspector, Claude Desktop vb.) Authorization: Bearer veya X-API-Key
/// başlığıyla kullanıcı bazlı kimlik doğrulaması yapmasını sağlar.
/// </summary>
public class McpApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    AppDbContext db,
    UserManager<ApplicationUser> userManager)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "McpApiKey";
    public const string TokenLoginProvider = "PatiVetMcp";
    public const string TokenName = "ApiKey";

    public static string GenerateApiKey()
    {
        var bytes = RandomNumberGenerator.GetBytes(24);
        return $"pv_{Convert.ToHexStringLower(bytes)}";
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = ExtractToken(Request);
        if (string.IsNullOrWhiteSpace(token))
            return AuthenticateResult.NoResult();

        var tokenRecord = await db.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.LoginProvider == TokenLoginProvider &&
                     t.Name == TokenName &&
                     t.Value == token,
                Context.RequestAborted);

        if (tokenRecord is null)
            return AuthenticateResult.Fail("Geçersiz MCP API anahtarı.");

        var user = await userManager.FindByIdAsync(tokenRecord.UserId);
        if (user is null)
            return AuthenticateResult.Fail("MCP API anahtarına bağlı kullanıcı bulunamadı.");

        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow)
            return AuthenticateResult.Fail("Kullanıcı hesabı pasif veya kilitli.");

        var roles = await userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.GivenName, user.FullName)
        };

        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(ticket);
    }

    private static string? ExtractToken(HttpRequest request)
    {
        if (request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            var value = authHeader.ToString().Trim();
            const string bearerPrefix = "Bearer ";
            if (value.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var bearerToken = value[bearerPrefix.Length..].Trim();
                if (!string.IsNullOrEmpty(bearerToken))
                    return bearerToken;
            }
        }

        if (request.Headers.TryGetValue("X-API-Key", out var apiKeyHeader))
        {
            var apiKey = apiKeyHeader.ToString().Trim();
            if (!string.IsNullOrEmpty(apiKey))
                return apiKey;
        }

        return null;
    }
}

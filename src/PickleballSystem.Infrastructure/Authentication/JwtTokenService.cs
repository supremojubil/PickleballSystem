using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PickleballSystem.Domain.Constants;
using PickleballSystem.Infrastructure.Identity;

namespace PickleballSystem.Infrastructure.Authentication;

public class JwtTokenService {
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> options) {
        _settings = options.Value;
    }

    public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(ApplicationUser user, IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions) {
        var claims = new List<Claim> {
            new Claim(AppClaimTypes.Subject, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(AppClaimTypes.Email, user.Email ?? string.Empty),
            new Claim(AppClaimTypes.FullName, user.FullName),
            new Claim(AppClaimTypes.SecurityStamp, user.SecurityStamp ?? string.Empty)
        };

        if (user.OrganizationId.HasValue) {
            claims.Add(new Claim(AppClaimTypes.OrganizationId, user.OrganizationId.Value.ToString()));
        }

        foreach (var role in roles) {
            claims.Add(new Claim(AppClaimTypes.Role, role));
        }

        foreach (var permission in permissions) {
            claims.Add(new Claim(AppClaimTypes.Permission, permission));
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;
        var expiresAtUtc = now.AddMinutes(_settings.AccessTokenMinutes);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return (tokenString, expiresAtUtc);
    }
}

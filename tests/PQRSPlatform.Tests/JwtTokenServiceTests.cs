using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Enums;
using PQRSPlatform.Infrastructure.Services;

namespace PQRSPlatform.Tests;

public class JwtTokenServiceTests
{
    private const string Secret = "test-secret-key-that-is-at-least-32-characters-long";

    private static IConfiguration BuildConfig(string issuer = "PQRSPlatform", string audience = "PQRSPlatform") =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = Secret,
                ["Jwt:Issuer"] = issuer,
                ["Jwt:Audience"] = audience
            })
            .Build();

    private static User CreateUser() => new()
    {
        Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        TenantId = TestTenantIds.TenantA,
        Email = "agent@demo.com",
        PasswordHash = "hash",
        FullName = "Agent User",
        Role = UserRole.Agent,
        IsActive = true
    };

    [Fact]
    public void GenerateToken_UsesIssuerAndAudienceFromConfiguration()
    {
        var service = new JwtTokenService(BuildConfig());

        var token = service.GenerateToken(CreateUser());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("PQRSPlatform", jwt.Issuer);
        Assert.Equal("PQRSPlatform", jwt.Audiences.Single());
    }

    [Fact]
    public void GenerateToken_ProducesTokenValidatedByApiParameters()
    {
        var service = new JwtTokenService(BuildConfig());
        var token = service.GenerateToken(CreateUser());

        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "PQRSPlatform",
            ValidAudience = "PQRSPlatform",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            ClockSkew = TimeSpan.Zero
        }, out _);

        Assert.Equal(CreateUser().Id.ToString(), principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal(CreateUser().TenantId.ToString(), principal.FindFirstValue("tenant_id"));
        Assert.Equal(UserRole.Agent.ToString(), principal.FindFirstValue(ClaimTypes.Role));
    }

    [Fact]
    public void GenerateToken_IsRejectedWhenIssuerDoesNotMatchValidation()
    {
        var service = new JwtTokenService(BuildConfig(issuer: "PQRSPlatform", audience: "PQRSPlatform"));
        var token = service.GenerateToken(CreateUser());

        var handler = new JwtSecurityTokenHandler();
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "pqrs-platform",
            ValidAudience = "PQRSPlatform",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            ClockSkew = TimeSpan.Zero
        };

        Assert.Throws<SecurityTokenInvalidIssuerException>(() =>
            handler.ValidateToken(token, parameters, out _));
    }
}
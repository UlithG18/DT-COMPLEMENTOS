using Microsoft.AspNetCore.Http;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Infrastructure.Cors;

namespace PQRSPlatform.Tests;

public class TenantCorsPolicyProviderTests
{
    private static FakeTenantRepository RepoWithTenant() => new()
    {
        Tenants =
        {
            new Tenant
            {
                Id = TestTenantIds.TenantA,
                Slug = "demo",
                IsActive = true,
                AllowedDomains = ["client.example.com"]
            }
        }
    };

    [Fact]
    public async Task GetPolicyAsync_AllowsOriginFromTenantAllowedDomains()
    {
        var provider = new TenantCorsPolicyProvider(RepoWithTenant(), []);
        var context = new DefaultHttpContext();
        context.Request.Headers.Origin = "https://client.example.com:8443";

        var policy = await provider.GetPolicyAsync(context, "DynamicCors");

        Assert.NotNull(policy);
        Assert.Contains("https://client.example.com:8443", policy!.Origins);
        Assert.Contains("*", policy.Methods);
        Assert.Contains("*", policy.Headers);
        Assert.True(policy.SupportsCredentials);
    }

    [Fact]
    public async Task GetPolicyAsync_RejectsOriginOutsideTenantAllowedDomains()
    {
        var provider = new TenantCorsPolicyProvider(RepoWithTenant(), []);
        var context = new DefaultHttpContext();
        context.Request.Headers.Origin = "https://evil.example.com";

        var policy = await provider.GetPolicyAsync(context, "DynamicCors");

        Assert.NotNull(policy);
        Assert.DoesNotContain("https://evil.example.com", policy!.Origins);
    }

    [Fact]
    public async Task GetPolicyAsync_AllowsConfiguredDevelopmentOrigins()
    {
        var provider = new TenantCorsPolicyProvider(new FakeTenantRepository(), ["http://localhost:5173"]);
        var context = new DefaultHttpContext();
        context.Request.Headers.Origin = "http://localhost:5173";

        var policy = await provider.GetPolicyAsync(context, "DynamicCors");

        Assert.NotNull(policy);
        Assert.Contains("http://localhost:5173", policy!.Origins);
        Assert.Contains("*", policy.Methods);
        Assert.Contains("*", policy.Headers);
        Assert.True(policy.SupportsCredentials);
    }
}
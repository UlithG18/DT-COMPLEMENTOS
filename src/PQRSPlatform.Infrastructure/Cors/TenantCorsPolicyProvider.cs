using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using PQRSPlatform.Domain.Interfaces;

namespace PQRSPlatform.Infrastructure.Cors;

public class TenantCorsPolicyProvider : ICorsPolicyProvider
{
    private readonly ITenantRepository _tenantRepository;
    private readonly string[] _devOrigins;

    public TenantCorsPolicyProvider(ITenantRepository tenantRepository, string[] devOrigins)
    {
        _tenantRepository = tenantRepository;
        _devOrigins = devOrigins;
    }

    public async Task<CorsPolicy?> GetPolicyAsync(HttpContext context, string? policyName)
    {
        var corsPolicy = new CorsPolicy();

        if (Uri.TryCreate(context.Request.Headers.Origin, UriKind.Absolute, out var origin))
        {
            var tenant = await _tenantRepository.GetByDomainAsync(origin.Host);

            if (tenant is not null)
            {
                corsPolicy.Origins.Add(origin.GetLeftPart(UriPartial.Authority));
                corsPolicy.Headers.Add("*");
                corsPolicy.Methods.Add("*");
                corsPolicy.SupportsCredentials = true;
                return corsPolicy;
            }
        }

        if (_devOrigins.Length > 0)
        {
            foreach (var devOrigin in _devOrigins)
            {
                corsPolicy.Origins.Add(devOrigin);
            }

            corsPolicy.Headers.Add("*");
            corsPolicy.Methods.Add("*");
            corsPolicy.SupportsCredentials = true;
        }

        return corsPolicy;
    }
}
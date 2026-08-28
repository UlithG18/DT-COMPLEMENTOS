using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PQRSPlatform.Application.Interfaces;

namespace PQRSPlatform.Infrastructure.Services;

public class CurrentTenant : ICurrentTenant
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentTenant(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext is null)
                return null;

            if (httpContext.Items.TryGetValue("TenantId", out var value) && value is Guid tenantIdFromItem)
                return tenantIdFromItem;

            var claim = httpContext.User?.FindFirst("tenant_id");
            if (claim is not null && Guid.TryParse(claim.Value, out var tenantIdFromClaim))
                return tenantIdFromClaim;

            return null;
        }
    }
}

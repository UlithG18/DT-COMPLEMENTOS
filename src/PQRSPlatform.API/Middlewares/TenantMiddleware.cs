using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.API.Middlewares;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private const string TenantIdKey = "TenantId";

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        Guid? tenantId = await ResolveTenantId(context);

        if (tenantId.HasValue)
        {
            context.Items[TenantIdKey] = tenantId.Value;
        }

        await _next(context);
    }

    private async Task<Guid?> ResolveTenantId(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tenantClaim = context.User.FindFirst("tenant_id");
            if (tenantClaim is not null && Guid.TryParse(tenantClaim.Value, out var tenantId))
            {
                return tenantId;
            }
        }

        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var headerTenantId)
            && Guid.TryParse(headerTenantId, out var headerId))
        {
            using var scope = context.RequestServices.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenant = await dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == headerId && t.IsActive);
            return tenant?.Id;
        }

        if (context.Request.Query.TryGetValue("apikey", out var apikey) && !string.IsNullOrEmpty(apikey))
        {
            using var scope = context.RequestServices.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenant = await dbContext.Tenants.FirstOrDefaultAsync(t => t.ApiKey == apikey && t.IsActive);
            if (tenant is not null)
            {
                return tenant.Id;
            }
        }

        return null;
    }
}

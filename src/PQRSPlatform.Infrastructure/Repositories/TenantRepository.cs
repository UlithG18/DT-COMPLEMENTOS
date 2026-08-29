using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Repositories;

public class TenantRepository : ITenantRepository
{
    private readonly AppDbContext _context;

    public TenantRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Tenant?> GetByIdAsync(Guid id)
    {
        return await _context.Tenants.FindAsync(id);
    }

    public async Task<Tenant?> GetBySlugAsync(string slug)
    {
        return await _context.Tenants.FirstOrDefaultAsync(t => t.Slug == slug);
    }

    public async Task<Tenant?> GetByApiKeyAsync(string apiKey)
    {
        return await _context.Tenants.FirstOrDefaultAsync(t => t.ApiKey == apiKey && t.IsActive);
    }

    public async Task<Tenant?> GetByDomainAsync(string host)
    {
        return await _context.Tenants.FirstOrDefaultAsync(t => t.AllowedDomains.Contains(host) && t.IsActive);
    }

    public async Task<IEnumerable<Tenant>> GetAllAsync()
    {
        return await _context.Tenants.ToListAsync();
    }

    public async Task<Tenant> CreateAsync(Tenant tenant)
    {
        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();
        return tenant;
    }

    public async Task<Tenant> UpdateAsync(Tenant tenant)
    {
        _context.Tenants.Update(tenant);
        await _context.SaveChangesAsync();
        return tenant;
    }
}

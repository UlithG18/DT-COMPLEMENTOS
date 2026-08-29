using Microsoft.EntityFrameworkCore;
using PQRSPlatform.Domain.Entities;
using PQRSPlatform.Domain.Interfaces;
using PQRSPlatform.Infrastructure.Data;

namespace PQRSPlatform.Infrastructure.Repositories;

public class TicketDeflectionRepository : ITicketDeflectionRepository
{
    private readonly AppDbContext _context;

    public TicketDeflectionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task CreateAsync(TicketDeflection deflection)
    {
        _context.TicketDeflections.Add(deflection);
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<TicketDeflection>> GetAllAsync(Guid tenantId)
    {
        return await _context.TicketDeflections
            .Where(d => d.TenantId == tenantId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();
    }

    public async Task<int> CountAsync(Guid tenantId)
    {
        return await _context.TicketDeflections.CountAsync(d => d.TenantId == tenantId);
    }
}